using System.Text;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Completions;

/// <summary>
///     Handles Tab-completion for shell commands. Collects matching builtins and
///     external commands, then decides how to respond based on the number of matches
///     and whether the user pressed Tab once or twice in a row.
///     <list type="bullet">
///         <item><b>0 matches</b> — emits a bell character.</item>
///         <item><b>1 match</b> — autocompletes the input with the single match.</item>
///         <item>
///             <b>2+ matches</b> — autocompletes to the longest common prefix (LCP);
///             if the previous key was also Tab, displays all candidates.
///         </item>
///     </list>
/// </summary>
public sealed class CommandCompletion(
    BuiltInCommandFetcher builtinCmdFetcher,
    ExternalCommandFetcher externalCmdFetcher,
    LongestCommonPrefixStrategy longestCommonPrefixStrategy)
{
    /// <summary>
    ///     Executes the tab-completion logic.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="prompt">The prefix to match against.</param>
    /// <param name="lastKey">The last key pressed (for double-tab detection).</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    /// <returns>The updated <see cref="ConsoleKey" /> for subsequent Tab-detection.</returns>
    public async Task<ConsoleKey> CompleteAsync(StringBuilder input, string prompt, ConsoleKey lastKey,
        CancellationToken cancellationToken)
    {
        var builtInMatches =
            await builtinCmdFetcher.WhereStartsWithAsync(prompt, cancellationToken).ConfigureAwait(false);
        var externalMatches =
            await externalCmdFetcher.WhereStartsWithAsync(prompt, cancellationToken).ConfigureAwait(false);
        string[] allMatches = builtInMatches.ToArray().Concat(externalMatches).Distinct().Order().ToArray();

        // Try to extract the longest common prefix (LCP) among all matches.
        // If an LCP exists that is longer than the current input, complete to the LCP instead of the full command.
        if (allMatches.Length > 1)
        {
            string? lcpMatch = longestCommonPrefixStrategy.Extract(allMatches);
            if (!string.IsNullOrWhiteSpace(lcpMatch))
                lastKey = AutoCompleteLcp(input, lcpMatch);
        }

        // No matches: emit a bell character.
        // One match: complete the command immediately.
        // Multiple matches: if previous key was Tab, display all matches; otherwise, emit a bell character.
        switch (allMatches.Length)
        {
            case 0:
                ConsoleUtils.RingBell();
                lastKey = ConsoleKey.None;
                break;
            case 1:
                lastKey = AutoCompleteCommand(input, allMatches.First());
                break;
            default:
                lastKey = HandleDoubleTab(input, prompt, lastKey, allMatches);
                break;
        }

        return lastKey;
    }

    /// <summary>
    ///     Double-tab behavior: if <paramref name="lastKey" /> is <see cref="ConsoleKey.Tab" />,
    ///     displays all matching commands separated by two spaces, then re-displays the
    ///     prompt with the original prefix so the user can continue typing.
    ///     Returns <see cref="ConsoleKey.None" /> when the previous key was not Tab.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="partial">The text typed so far (prefix to match).</param>
    /// <param name="lastKey">The key pressed immediately before this Tab.</param>
    /// <param name="commands">The sorted array of all matching command names.</param>
    /// <returns>
    ///     The <see cref="ConsoleKey" /> corresponding to the last character of
    ///     <paramref name="partial" />, or <see cref="ConsoleKey.None" /> if the
    ///     previous key was not Tab.
    /// </returns>
    private static ConsoleKey HandleDoubleTab(StringBuilder input, string partial, ConsoleKey lastKey,
        string[] commands)
    {
        if (lastKey != ConsoleKey.Tab)
        {
            ConsoleUtils.RingBell();
            return ConsoleKey.None;
        }

        // Show all commands that match the current input, separated by two spaces.
        Console.WriteLine();
        PrintCommands(commands);

        ConsoleUtils.WritePrompt(input.ToString());

        return ConsoleUtils.GetLastKeyOrDefault(partial);
    }

    /// <summary>
    ///     Multiple-match behavior: clears the current console input and replaces it
    ///     with the longest common prefix (LCP) of all matching commands. Unlike
    ///     <see cref="AutoCompleteCommand" />, no trailing space is appended because the
    ///     completion is partial.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="lcp">The longest common prefix shared by all matching commands.</param>
    /// <returns>
    ///     The <see cref="ConsoleKey" /> corresponding to the last character of
    ///     <paramref name="lcp" />, or <see cref="ConsoleKey.None" /> if it cannot be parsed.
    /// </returns>
    private static ConsoleKey AutoCompleteLcp(StringBuilder input, string lcp)
    {
        ConsoleUtils.ClearPrompt(input.Length);

        // Append the completed command and a trailing space to the input buffer, then write it to the console.
        input.Clear();
        input.Append(lcp);
        Console.Write(input.ToString());

        return ConsoleUtils.GetLastKeyOrDefault(lcp);
    }

    /// <summary>
    ///     Single-match behavior: clears the current console input and replaces it with
    ///     the completed command followed by a trailing space.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cmd">The fully matched command name.</param>
    /// <returns><see cref="ConsoleKey.Spacebar" />, reflecting the trailing space appended.</returns>
    private static ConsoleKey AutoCompleteCommand(StringBuilder input, string cmd)
    {
        ConsoleUtils.ClearPrompt(input.Length);

        // Append the completed command and a trailing space to the input buffer, then write it to the console.
        input.Clear();
        input.Append(cmd);
        input.Append(' ');
        Console.Write(input.ToString());

        return ConsoleKey.Spacebar;
    }

    /// <summary>
    ///     Writes all matching command names to the console, separated by two spaces.
    ///     Trailing whitespace is trimmed from the final output.
    /// </summary>
    /// <param name="commands">The command names to display.</param>
    private static void PrintCommands(params string[] commands)
    {
        var sb = new StringBuilder();
        foreach (string command in commands)
        {
            sb.Append(command);
            sb.Append("  ");
        }

        Console.Write(sb.ToString().Trim());
    }
}