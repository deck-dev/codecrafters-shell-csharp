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
    private int _tabState;

    /// <summary>
    /// Reads user input character-by-character using <see cref="Console.ReadKey(bool)"/>,
    /// intercepting special keys before they reach the input buffer.
    /// <para>
    /// <b>Tab</b> triggers autocompletion. The current input is first matched against
    /// builtin command names; if no builtin matches, external commands found in
    /// <c>PATH</c> are searched. When a match is found the input is replaced with the
    /// full command name followed by a space. When no match is found a bell character
    /// (<c>\x07</c>) is emitted.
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

                switch (keyInfo.Key)
                {
                    case ConsoleKey.Enter:
                        Console.WriteLine();
                        return input.ToString().TrimStart();

                    case ConsoleKey.Backspace:
                        HandleBackspace(input);
                        break;

                    case ConsoleKey.Tab:
                        await HandleTabAsync(input, cancellationToken);
                        break;

                    default:
                        HandleCharacter(input, keyInfo);
                        break;
                }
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
    /// Attempts to autocomplete the current input against builtins first,
    /// then external commands in <c>PATH</c>. Emits a bell when no match is found.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private async Task HandleTabAsync(StringBuilder input, CancellationToken cancellationToken = default)
    {
        string partial = input.ToString();
        const int firstTab = 0;
        const int secondTab = 1;
        switch (_tabState)
        {
            // First tab, set the flag and emit a bell to indicate we're in autocompletion mode.
            case firstTab:
                
                // Fetch all the commands that start with the current input, both builtin and external.
                // string? cmd = await builtinCmdFetcher.FirstThatStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
                // if(string.IsNullOrWhiteSpace(cmd))
                //     cmd = await externalCmdFetcher.FirstThatStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);               
                // if(string.IsNullOrWhiteSpace(cmd))
                //     RingBell();
                // else
                //     WriteCompleteCommand(cmd);
                RingBell();
                _tabState = secondTab;
                break;
            // Second consecutive tab, perform autocompletion.
            case secondTab:
                // Fetch all the commands that start with the current input, both builtin and external.
                var builtInMatches = await builtinCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
                var externalMatches = await externalCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        
                string[] allMatches = builtInMatches.ToArray().Concat(externalMatches).Order().ToArray();
                if (allMatches.Length != 0)
                {
                    // Show all commands that match the current input, separated by two spaces.
                    Console.WriteLine();
                    DisplayCommands(allMatches);
                    
                    // Display a new prompt with the original command prefix
                    Console.WriteLine();
                    Console.Write("$ ");
                    input.Clear();
                    input.Append(partial);
                    Console.Write(input.ToString());
                    _tabState = firstTab;
                }
                else
                    RingBell();
                break;
        }

        return;

        void RingBell() => Console.Write('\x07');

        void WriteCompleteCommand(string cmd)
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

