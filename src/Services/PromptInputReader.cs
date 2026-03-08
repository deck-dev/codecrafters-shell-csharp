using System.Text;
using Codecrafters.Shell.Completions;
using Codecrafters.Shell.History;

namespace Codecrafters.Shell.Services;

/// <summary>
///     Reads user input from the console character-by-character, providing
///     real-time Tab autocompletion for both builtin and external commands.
/// </summary>
public sealed class PromptInputReader(
    CommandHistory history,
    CommandCompletion commandCompletion,
    ArgumentCompletion argumentCompletion)
{
    private ConsoleKey _lastKey;

    /// <summary>
    ///     Reads user input character-by-character using <see cref="Console.ReadKey(bool)" />,
    ///     intercepting special keys before they reach the input buffer.
    ///     <para>
    ///         <b>Tab</b> triggers autocompletion via <see cref="HandleTabAsync" />. When a
    ///         single match is found the input is completed immediately. When multiple matches
    ///         exist, a second consecutive Tab (detected through <see cref="_lastKey" />) displays
    ///         all candidates. No match emits a bell character (<c>\x07</c>).
    ///     </para>
    ///     <para>
    ///         <b>Backspace</b> removes the last character from the current input.
    ///     </para>
    ///     <para>
    ///         <b>Enter</b> finalizes the input and returns the trimmed result.
    ///     </para>
    /// </summary>
    /// <returns>The complete user input line, trimmed of leading whitespace.</returns>
    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        // Console.ReadKey(intercept: true) does not reliably suppress terminal echo
        // on all platforms (e.g. Linux PTY used by the codecrafters tester).
        // Fall back to Console.ReadLine() when stdin is redirected.
        if (Console.IsInputRedirected)
            return Console.ReadLine()?.Trim() ?? string.Empty;

        try
        {
            return await ReadInteractiveAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            // ReadKey not supported in this environment — fall back to ReadLine.
            return Console.ReadLine()?.Trim() ?? string.Empty;
        }
    }

    private async Task<string> ReadInteractiveAsync(CancellationToken cancellationToken)
    {
        var input = new StringBuilder();
        while (true)
            try
            {
                var keyInfo = Console.ReadKey(true);
                var lastKey = ConsoleKey.None;

                // Char read loop
                switch (keyInfo.Key)
                {
                    case ConsoleKey.Enter:
                        Console.WriteLine();
                        return input.ToString().Trim();

                    case ConsoleKey.Backspace:
                        HandleBackspace(input);
                        break;
                    
                    case ConsoleKey.UpArrow:
                        HandleArrows(ConsoleKey.UpArrow, input);
                        break;
                    
                    case ConsoleKey.DownArrow:
                        HandleArrows(ConsoleKey.DownArrow, input);
                        break;

                    case ConsoleKey.Tab:
                        lastKey = await HandleTabAsync(input, cancellationToken).ConfigureAwait(false);
                        break;

                    default:
                        HandleCharacter(input, keyInfo);
                        break;
                }

                // Keep track of the last key pressed for Tab single/double detection.
                _lastKey = lastKey != ConsoleKey.None ? lastKey : keyInfo.Key;
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
    }

    private void HandleArrows(ConsoleKey key, StringBuilder input)
    {
        var entry = key switch
        {
            ConsoleKey.UpArrow => history.Previous(),
            ConsoleKey.DownArrow => history.Next(),
            _ => null
        };
        
        if (entry is null)
            return;
        
        string prompt = entry.Stringify(false);
        ConsoleUtils.ClearPrompt(input.Length);
        input.Clear();
        input.Append(prompt);
        Console.Write(prompt);
    }
    
    /// <summary>
    ///     Removes the last character from the input buffer and the console.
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
    ///     Handles a Tab key press by collecting all matching commands (builtins and
    ///     external) and branching on the number of matches:
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private async Task<ConsoleKey> HandleTabAsync(StringBuilder input, CancellationToken cancellationToken)
    {
        string[] args = input.ToString().Split(' ');

        switch (args.Length)
        {
            case 0:
                break;
            case 1:
                return await commandCompletion
                    .CompleteAsync(input, args.First(), _lastKey, cancellationToken)
                    .ConfigureAwait(false);
            default:
                return await argumentCompletion
                    .CompleteAsync(input, args.Last(), _lastKey, cancellationToken)
                    .ConfigureAwait(false);
        }

        return ConsoleKey.None;
    }

    /// <summary>
    ///     Appends a printable character to the input buffer and echoes it to the console.
    ///     Non-printable characters (null char) are ignored.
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
}