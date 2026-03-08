// File documentation: part of the Codecrafters.Shell implementation.
using System.Text;

namespace Codecrafters.Shell.Services;

/// <summary>
/// Reads user input from the console character-by-character, providing
/// real-time Tab autocompletion for both builtin and external commands.
/// </summary>
public sealed class PromptInputReader(
    BuiltInCommandFetcher builtinCmdFetcher,
    ExternalCommandFetcher externalCmdFetcher)
{
    private ConsoleKey _lastKey;
    
    /// <summary>
    /// Reads user input character-by-character using <see cref="Console.ReadKey(bool)"/>,
    /// intercepting special keys before they reach the input buffer.
    /// <para>
    /// All <c>ReadKey</c> calls happen exclusively in this loop. Tab single/double
    /// detection works by cooperation with <see cref="HandleTabAsync"/>: when Tab is
    /// pressed, <c>HandleTabAsync</c> starts a timeout delay. The next key read here
    /// cancels that delay via <see cref="_tabCts"/>, and this loop then decides whether
    /// to run the single-tab or double-tab path based on the key that was pressed.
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
                        await HandleTabAsync(input, cancellationToken).ConfigureAwait(false);
                        break;

                    default:
                        HandleCharacter(input, keyInfo);
                        break;
                }
                
                // Keep track of the last key pressed for Tab single/double detection.
                _lastKey = keyInfo.Key;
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
    /// Waits for the tab timeout to elapse. If the timeout completes without being
    /// canceled (i.e. no key arrived in the main loop), executes single-tab behavior.
    /// If canceled by a new key press, returns immediately — the main loop handles
    /// the decision.
    /// <para>
    /// This method never calls <see cref="Console.ReadKey(bool)"/>; all key reading
    /// is done exclusively by the main <see cref="ReadAsync"/> loop.
    /// </para>
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private async Task HandleTabAsync(StringBuilder input, CancellationToken cancellationToken)
    {
        string partial = input.ToString();
        var builtInMatches = await builtinCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        var externalMatches = await externalCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        string[] allMatches = builtInMatches.ToArray().Concat(externalMatches).Order().ToArray();

        switch (allMatches.Length)
        {
            case 0:
                RingBell();
                break;
            case 1:
                await HandleSingleTabAsync(input, allMatches[0], cancellationToken).ConfigureAwait(false);
                break;
            default:
                await HandleDoubleTabAsync(input, partial, allMatches, cancellationToken).ConfigureAwait(false);
                break;
        }
    }

    /// <summary>
    /// Single-tab behavior: autocomplete with the first matching command.
    /// Searches builtins first, then external commands in <c>PATH</c>.
    /// If a match is found the prompt is replaced with the full command name
    /// followed by a space. Otherwise, a bell character is emitted.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="command">The text typed so far (prefix to match).</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private Task HandleSingleTabAsync(StringBuilder input, string command, CancellationToken cancellationToken)
    {
        WriteCompleteCommand(input, command);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Double-tab behavior: display all matching commands.
    /// Collects matches from both builtins and external commands, sorts them,
    /// prints them separated by two spaces, then re-displays the prompt with
    /// the original prefix so the user can continue typing.
    /// If no matches exist a bell character is emitted.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="partial">The text typed so far (prefix to match).</param>
    /// <param name="commands"></param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private Task HandleDoubleTabAsync(StringBuilder input, string partial, string[] commands, CancellationToken cancellationToken)
    {
        if (_lastKey != ConsoleKey.Tab)
            return Task.CompletedTask;
        
        if (commands.Length != 0)
        {
            // Show all commands that match the current input, separated by two spaces.
            Console.WriteLine();
            DisplayCommands(commands);

            // Display a new prompt with the original command prefix.
            Console.WriteLine();
            Console.Write("$ ");
            input.Clear();
            input.Append(partial);
            Console.Write(input.ToString());
        }
        else
        {
            RingBell();
        }
        return Task.CompletedTask;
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
    private static void WriteCompleteCommand(StringBuilder input, string cmd)
    {
        // Erase the current input by writing backspaces over each character,
        // then overwrite with spaces and backspace again to clear the line.
        int length = input.Length;
        Console.Write(new string('\b', length));
        Console.Write(new string(' ', length));
        Console.Write(new string('\b', length));

        input.Clear();
        input.Append(cmd);
        input.Append(' ');
        Console.Write(input.ToString());
    }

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
