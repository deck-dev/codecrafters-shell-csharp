// File documentation: part of the Codecrafters.Shell implementation.
using System.Text;

namespace Codecrafters.Shell.Services;

/// <summary>
/// Reads user input from the console character-by-character, providing
/// real-time Tab autocompletion for both builtin and external commands.
/// </summary>
public sealed class PromptInputReader(
    BuiltInCommandFetcher builtinCmdFetcher,
    ExternalCommandFetcher externalCmdFetcher,
    Lcp lcp)
{
    private ConsoleKey? _lastKey;
    
    /// <summary>
    /// Reads user input character-by-character using <see cref="Console.ReadKey(bool)"/>,
    /// intercepting special keys before they reach the input buffer.
    /// <para>
    /// <b>Tab</b> triggers autocompletion via <see cref="HandleTabAsync"/>. When a
    /// single match is found the input is completed immediately. When multiple matches
    /// exist, a second consecutive Tab (detected through <see cref="_lastKey"/>) displays
    /// all candidates. No match emits a bell character (<c>\x07</c>).
    /// </para>
    /// <para>
    /// <b>Backspace</b> removes the last character from the current input.
    /// </para>
    /// <para>
    /// <b>Enter</b> finalizes the input and returns the trimmed result.
    /// </para>
    /// </summary>
    /// <returns>The complete user input line, trimmed of leading whitespace.</returns>
    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        var input = new StringBuilder();
        while (true)
        {
            try
            {
                var keyInfo = Console.ReadKey(intercept: true);
                ConsoleKey? lastKey = null;
                
                // Char read loop
                switch (keyInfo.Key)
                {
                    case ConsoleKey.Enter:
                        Console.WriteLine();
                        return input.ToString().TrimStart();

                    case ConsoleKey.Backspace:
                        HandleBackspace(input);
                        break;

                    case ConsoleKey.Tab:
                        lastKey = await HandleTabAsync(input, cancellationToken).ConfigureAwait(false);
                        break;

                    default:
                        HandleCharacter(input, keyInfo);
                        break;
                }
                
                // Keep track of the last key pressed for Tab single/double detection.
                _lastKey = lastKey ?? keyInfo.Key;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }

    /// <summary>
    /// Removes the last character from the input buffer and the console.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    private static void HandleBackspace(StringBuilder input)
    {
        if (input.Length <= 0) 
            return;
        input.Remove(input.Length - 1, 1);
        Console.Write("\b \b");
    }
    
    /// <summary>
    /// Handles a Tab key press by collecting all matching commands (builtins and
    /// external) and branching on the number of matches:
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private async Task<ConsoleKey?> HandleTabAsync(StringBuilder input, CancellationToken cancellationToken)
    {
        string partial = input.ToString();
        var builtInMatches = await builtinCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        var externalMatches = await externalCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        string[] allMatches = builtInMatches.ToArray().Concat(externalMatches).Distinct().Order().ToArray();
        
        // Try to extract the longest common prefix (LCP) among all matches.
        // If an LCP exists that is longer than the current input, complete to the LCP instead of the full command.
        if (allMatches.Length > 1)
        {
            string? lcpMatch = lcp.Extract(allMatches);
            if (!string.IsNullOrWhiteSpace(lcpMatch))
                return AutoCompleteLcp(input, lcpMatch);
        }
        
        // No matches: emit a bell character.
        // One match: complete the command immediately.
        // Multiple matches: if previous key was Tab, display all matches; otherwise, emit a bell character.
        switch (allMatches.Length)
        {
            case 0:
                RingBell();
                return null;
            case 1:
                return AutoCompleteCommand(input, allMatches[0]);
            default:
                if(_lastKey != ConsoleKey.Tab)
                    RingBell();
                return HandleDoubleTab(input, partial, allMatches);
        }
    }

    /// <summary>
    /// Double-tab behavior: if the previous key was also Tab (detected via
    /// <see cref="_lastKey"/>), displays all matching commands separated by two spaces,
    /// then re-displays the prompt with the original prefix so the user can continue
    /// typing. If no matches exist a bell character is emitted.
    /// Does nothing when the previous key was not Tab.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="partial">The text typed so far (prefix to match).</param>
    /// <param name="commands">The sorted array of all matching command names.</param>
    private ConsoleKey? HandleDoubleTab(StringBuilder input, string partial, string[] commands)
    {
        if(_lastKey != ConsoleKey.Tab)
            return null;
        
        // Show all commands that match the current input, separated by two spaces.
        Console.WriteLine();
        DisplayCommands(commands);

        // Display a new prompt with the original command prefix.
        Console.WriteLine();
        Console.Write("$ ");
        input.Clear();
        input.Append(partial);
        Console.Write(input.ToString());
        
        return GetLastKeyOrDefault(partial);
    }

    private static ConsoleKey? GetLastKeyOrDefault(string partial)
    {
        // Update _lastKey to the current Tab key so that if the user presses Tab again
        if(Enum.TryParse<ConsoleKey>(char.ToUpper(partial.LastOrDefault()).ToString(), out var key))
            return key;
        return null;
    }

    /// <summary>
    /// Emits a bell character to signal that no autocompletion match was found.
    /// </summary>
    private static void RingBell() => Console.Write('\x07');

    /// <summary>
    /// Clears the current console input and replaces it with the completed command
    /// followed by a trailing space.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cmd">The fully matched command name.</param>
    private static ConsoleKey? AutoCompleteCommand(StringBuilder input, string cmd)
    {
        ClearPrompt(input);
        
        // Append the completed command and a trailing space to the input buffer, then write it to the console.
        input.Clear();
        input.Append(cmd);
        input.Append(' ');
        Console.Write(input.ToString());
        
        return ConsoleKey.Spacebar;
    }

    private static ConsoleKey? AutoCompleteLcp(StringBuilder input, string lcp)
    {
        ClearPrompt(input);

        // Append the completed command and a trailing space to the input buffer, then write it to the console.
        input.Clear();
        input.Append(lcp);
        Console.Write(input.ToString());
        
        return GetLastKeyOrDefault(lcp);
    }
    
    /// <summary>
    /// Erase current text from console.
    /// </summary>
    /// <param name="input">Current input to be cleared.</param>
    private static void ClearPrompt(StringBuilder input) 
        => Console.Write(new string('\b', input.Length) + new string(' ', input.Length) + new string('\b', input.Length));

    /// <summary>
    /// Appends a printable character to the input buffer and echoes it to the console.
    /// Non-printable characters (null char) are ignored.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="keyInfo">The key press information.</param>
    private static void HandleCharacter(StringBuilder input, ConsoleKeyInfo keyInfo)
    {
        if (keyInfo.KeyChar == '\0') 
            return;
        input.Append(keyInfo.KeyChar);
        Console.Write(keyInfo.KeyChar);
    }
    
    /// <summary>
    /// Replaces the current console input with the completed command followed by a space.
    /// </summary>
    /// <param name="commands">The list of fully completed command names.</param>
    private static void DisplayCommands(params string[] commands)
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
