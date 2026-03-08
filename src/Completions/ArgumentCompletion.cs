using System.Text;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Completions;

/// <summary>
/// Handles Tab-completion for shell Arguments. Collects matching builtins and
/// external Arguments, then decides how to respond based on the number of matches
/// and whether the user pressed Tab once or twice in a row.
/// <list type="bullet">
///   <item><b>0 matches</b> — emits a bell character.</item>
///   <item><b>1 match</b> — autocompletes the input with the single match.</item>
///   <item><b>2+ matches</b> — autocompletes to the longest common prefix (LCP);
///         if the previous key was also Tab, displays all candidates.</item>
/// </list>
/// </summary>
public sealed class ArgumentCompletion(
    Lcp lcp) : ICommand<ArgumentCompletionRequest, ArgumentCompletionResponse>
{
    /// <summary>
    /// Executes the tab-completion logic for the given <paramref name="request"/>.
    /// Gathers all matching Arguments (builtin and external), attempts LCP completion
    /// when multiple matches exist, then dispatches to the appropriate handler
    /// (bell, single-complete, or double-tab display).
    /// </summary>
    /// <param name="request">
    /// Contains the current <see cref="ArgumentCompletionRequest.Input"/> buffer,
    /// the <see cref="ArgumentCompletionRequest.LastKey"/> pressed, and the
    /// <see cref="ArgumentCompletionRequest.Prompt"/> prefix to match against.
    /// </param>
    /// <param name="cancellationToken">External cancellation token.</param>
    /// <returns>
    /// A <see cref="ArgumentCompletionResponse"/> carrying the updated
    /// <see cref="ConsoleKey"/> to be stored as the last key for subsequent
    /// Tab-detection.
    /// </returns>
    public Task<ArgumentCompletionResponse> ExecuteAsync(ArgumentCompletionRequest request,
        CancellationToken cancellationToken)
    {
        var input = request.Input;
        var lastKey = request.LastKey;
        string prompt = request.Prompt;
        
        string[] filenames = GetFilenamesThatStartsWith(prompt);

        // Try to extract the longest common prefix (LCP) among all matches.
        // If an LCP exists that is longer than the current input, complete to the LCP instead of the full Argument.
        if (filenames.Length > 1)
        {
            string? lcpMatch = lcp.Extract(filenames);
            if (!string.IsNullOrWhiteSpace(lcpMatch))
                lastKey = AutoCompleteLcp(input, lcpMatch);
        }

        // No matches: emit a bell character.
        // One match: complete the Argument immediately.
        // Multiple matches: if previous key was Tab, display all matches; otherwise, emit a bell character.
        switch (filenames.Length)
        {
            case 0:
                ConsoleUtils.RingBell();
                lastKey = ConsoleKey.None;
                break;
            // case 1:
            //     lastKey = AutoCompleteArgument(input, filenames.First());
            //     break;
            // default:
            //     if (lastKey != ConsoleKey.Tab)
            //         ConsoleUtils.RingBell();
            //     lastKey = HandleDoubleTab(input, prompt, lastKey, filenames);
            //     break;
            default:
                 lastKey = AutoCompleteArgument(input, prompt, filenames.First());
                 break;
        }
        
        var response = new ArgumentCompletionResponse(lastKey);
        return Task.FromResult(response);
    }

    private static string[] GetFilenamesThatStartsWith(string prompt)
    {
        // Split the prompt into a directory part and a filename prefix.
        // If the prompt contains no directory separator, search the current directory.
        string searchDir = Path.GetDirectoryName(prompt) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : Directory.GetCurrentDirectory();
        string filePrefix = Path.GetFileName(prompt);

        string[] filenames = Directory.Exists(searchDir)
            ? Directory.GetFiles(searchDir, $"{filePrefix}*")
            : [];
        return filenames.Select(Path.GetFileName).Where(f => !string.IsNullOrWhiteSpace(f)).ToArray()!;
    }

    /// <summary>
    /// Double-tab behavior: if <paramref name="lastKey"/> is <see cref="ConsoleKey.Tab"/>,
    /// displays all matching Arguments separated by two spaces, then re-displays the
    /// prompt with the original prefix so the user can continue typing.
    /// Returns <see cref="ConsoleKey.None"/> when the previous key was not Tab.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="partial">The text typed so far (prefix to match).</param>
    /// <param name="lastKey">The key pressed immediately before this Tab.</param>
    /// <param name="arguments">The sorted array of all matching Argument names.</param>
    /// <returns>
    /// The <see cref="ConsoleKey"/> corresponding to the last character of
    /// <paramref name="partial"/>, or <see cref="ConsoleKey.None"/> if the
    /// previous key was not Tab.
    /// </returns>
    private static ConsoleKey HandleDoubleTab(StringBuilder input, string partial, ConsoleKey lastKey, string[] arguments)
    {
        if (lastKey != ConsoleKey.Tab)
            return ConsoleKey.None;

        // Show all Arguments that match the current input, separated by two spaces.
        Console.WriteLine();
        DisplayArguments(arguments);

        // Display a new prompt with the original Argument prefix.
        Console.WriteLine();
        Console.Write("$ ");
        input.Clear();
        input.Append(partial);
        Console.Write(input.ToString());

        return ConsoleUtils.GetLastKeyOrDefault(partial);
    }

    /// <summary>
    /// Single-match behavior: erases the partial argument (the last token) from the
    /// console and the input buffer, then appends the fully matched argument followed
    /// by a trailing space. The rest of the command line (before the last argument) is
    /// left intact.
    /// </summary>
    /// <param name="input">The current input buffer (full command line).</param>
    /// <param name="prompt">The partial argument being completed (last token).</param>
    /// <param name="fullArgument">The fully matched argument name.</param>
    /// <returns><see cref="ConsoleKey.Spacebar"/>, reflecting the trailing space appended.</returns>
    private static ConsoleKey AutoCompleteArgument(StringBuilder input, string prompt, string fullArgument)
    {
        // Erase only the partial argument from the console.
        ConsoleUtils.ClearPrompt(prompt.Length);

        // Remove the partial argument from the end of the input buffer.
        input.Remove(input.Length - prompt.Length, prompt.Length);

        // Append the completed argument and a trailing space.
        input.Append(fullArgument);
        input.Append(' ');
        Console.Write(fullArgument + " ");

        return ConsoleKey.Spacebar;
    }

    /// <summary>
    /// Multiple-match behavior: clears the current console input and replaces it
    /// with the longest common prefix (LCP) of all matching Arguments. Unlike
    /// <see cref="AutoCompleteArgument"/>, no trailing space is appended because the
    /// completion is partial.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="lcp">The longest common prefix shared by all matching Arguments.</param>
    /// <returns>
    /// The <see cref="ConsoleKey"/> corresponding to the last character of
    /// <paramref name="lcp"/>, or <see cref="ConsoleKey.None"/> if it cannot be parsed.
    /// </returns>
    private static ConsoleKey AutoCompleteLcp(StringBuilder input, string lcp)
    {
        ConsoleUtils.ClearPrompt(input.Length);

        // Append the completed Argument and a trailing space to the input buffer, then write it to the console.
        input.Clear();
        input.Append(lcp);
        Console.Write(input.ToString());

        return ConsoleUtils.GetLastKeyOrDefault(lcp);
    }
    
    /// <summary>
    /// Writes all matching Argument names to the console, separated by two spaces.
    /// Trailing whitespace is trimmed from the final output.
    /// </summary>
    /// <param name="args">The Argument names to display.</param>
    private static void DisplayArguments(params string[] args)
    {
        var sb = new StringBuilder();
        foreach (string arg in args)
        {
            sb.Append(arg);
            sb.Append("  ");
        }
        Console.Write(sb.ToString().Trim());
    }
}