using System.Text;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Completions.Argument;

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
    FileSystemFetcher fileSystemFetcher,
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
        
        var entries = fileSystemFetcher.GetEntriesThatStartsWith(prompt)
            .OrderBy(x => x.FullName).ToArray();
        string[] names = entries.Select(e => e.Name).ToArray();

        // Try to extract the longest common prefix (LCP) among all matches.
        // If an LCP exists that is longer than the current input, complete to the LCP instead of the full Argument.
        if (names.Length > 1)
        {
            string? lcpMatch = lcp.Extract(names);
            if (!string.IsNullOrWhiteSpace(lcpMatch))
                lastKey = AutoCompleteLcp(input, prompt, lcpMatch);
        }

        // No matches: emit a bell character.
        // One match: complete the Argument immediately.
        // Multiple matches: if previous key was Tab, display all matches; otherwise, emit a bell character.
        switch (entries.Length)
        {
            case 0:
                ConsoleUtils.RingBell();
                lastKey = ConsoleKey.None;
                break;
            case 1:
                 lastKey = AutoCompleteEntry(input, prompt, entries.First());
                 break;
            default:
                lastKey = HandleDoubleTab(input, prompt, lastKey, entries);
                break;
        }
        
        var response = new ArgumentCompletionResponse(lastKey);
        return Task.FromResult(response);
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
    /// <param name="entries">The sorted array of all matching Argument names.</param>
    /// <returns>
    /// The <see cref="ConsoleKey"/> corresponding to the last character of
    /// <paramref name="partial"/>, or <see cref="ConsoleKey.None"/> if the
    /// previous key was not Tab.
    /// </returns>
    private static ConsoleKey HandleDoubleTab(StringBuilder input, string partial, ConsoleKey lastKey, FileSystemInfo[] entries)
    {
        if (lastKey != ConsoleKey.Tab)
        {
            ConsoleUtils.RingBell();
            return ConsoleKey.None;
        }

        // Show all Arguments that match the current input, separated by two spaces.
        Console.WriteLine();
        PrintEntries(entries);

        // Display a new prompt with the original Argument prefix.
        Console.WriteLine();
        Console.Write("$ ");
        input.Clear();
        input.Append(partial);
        Console.Write(input.ToString());

        return ConsoleUtils.GetLastKeyOrDefault(partial);
    }
    
    /// <summary>
    /// Multiple-match behavior: erases the partial argument from the console and
    /// the input buffer, then appends the longest common prefix (LCP) of all
    /// matching entries. Unlike <see cref="AutoCompleteEntry"/>, no trailing
    /// space or separator is appended because the completion is partial.
    /// </summary>
    /// <param name="input">The current input buffer (full command line).</param>
    /// <param name="prompt">The partial argument being completed (last token).</param>
    /// <param name="lcpValue">The longest common prefix shared by all matching entries.</param>
    /// <returns>
    /// The <see cref="ConsoleKey"/> corresponding to the last character of
    /// <paramref name="lcpValue"/>, or <see cref="ConsoleKey.None"/> if it cannot be parsed.
    /// </returns>
    private static ConsoleKey AutoCompleteLcp(StringBuilder input, string prompt, string lcpValue)
    {
        // Erase only the partial argument from the console.
        ConsoleUtils.ClearPrompt(prompt.Length);

        // Remove the partial argument from the end of the input buffer.
        input.Remove(input.Length - prompt.Length, prompt.Length);

        // Append the LCP (no trailing space — completion is partial).
        input.Append(lcpValue);
        Console.Write(lcpValue);

        return ConsoleUtils.GetLastKeyOrDefault(lcpValue);
    }

    /// <summary>
    /// Single-match behavior: erases the partial argument (the last token) from the
    /// console and the input buffer, then appends the fully matched argument.
    /// For files a trailing space is appended; for directories a trailing
    /// <see cref="Path.DirectorySeparatorChar"/> is appended so the user can
    /// continue tab-completing into the directory.
    /// </summary>
    /// <param name="input">The current input buffer (full command line).</param>
    /// <param name="prompt">The partial argument being completed (last token).</param>
    /// <param name="entry">The matched file-system entry.</param>
    /// <returns>
    /// <see cref="ConsoleKey.Spacebar"/> for files;
    /// the <see cref="ConsoleKey"/> of the separator character for directories.
    /// </returns>
    private static ConsoleKey AutoCompleteEntry(StringBuilder input, string prompt, FileSystemInfo entry)
    {
        // Erase only the partial argument from the console.
        ConsoleUtils.ClearPrompt(prompt.Length);

        // Remove the partial argument from the end of the input buffer.
        input.Remove(input.Length - prompt.Length, prompt.Length);

        string name = PrintEntry(input, entry, out bool isDirectory);

        return isDirectory
            ? ConsoleUtils.GetLastKeyOrDefault(name)
            : ConsoleKey.Spacebar;
    }
    
    /// <summary>
    /// Writes all matching entry names to the console, separated by two spaces.
    /// Only the file/directory name is displayed (not the full relative path).
    /// Trailing whitespace is trimmed from the final output.
    /// </summary>
    /// <param name="entries">The file-system entries to display.</param>
    private static void PrintEntries(params FileSystemInfo[] entries)
    {
        var sb = new StringBuilder();
        foreach (var entry in entries)
        {
            sb.Append(entry.Name);
            if (entry is DirectoryInfo)
                sb.Append(Path.DirectorySeparatorChar);
            sb.Append("  ");
        }
        Console.Write(sb.ToString().TrimEnd());
    }
    
    /// <summary>
    /// Appends the relative path of the entry (plus a trailing separator for
    /// directories or a space for files) to <paramref name="input"/> and writes
    /// the same text to the console.
    /// </summary>
    /// <param name="input">The buffer to append to.</param>
    /// <param name="entry">The matched file-system entry.</param>
    /// <param name="isDirectory">Set to <c>true</c> when the entry is a directory.</param>
    /// <returns>The relative path (without the trailing suffix).</returns>
    private static string PrintEntry(StringBuilder input, FileSystemInfo entry, out bool isDirectory)
    {
        string name = Path.GetRelativePath(Directory.GetCurrentDirectory(), entry.FullName);
        isDirectory = entry is DirectoryInfo;
        string suffix = isDirectory ? Path.DirectorySeparatorChar.ToString() : " ";

        // Append the completed argument and the appropriate suffix.
        input.Append(name);
        input.Append(suffix);
        Console.Write(name + suffix);
        return name;
    }
}