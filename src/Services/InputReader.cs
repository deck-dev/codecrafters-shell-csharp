// File documentation: part of the Codecrafters.Shell implementation.
using System.Text;
using Codecrafters.Shell.Commands;

namespace Codecrafters.Shell.Services;

/// <summary>
/// Reads user input from the console character-by-character, providing
/// real-time Tab autocompletion for both builtin and external commands.
/// </summary>
public sealed class InputReader(ExternalCommandFetcher fetcher)
{
    /// <summary>
    /// All known builtin command names used for Tab autocompletion.
    /// </summary>
    private static readonly string[] Builtins = CommandNames.List().ToArray();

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
    public string Read()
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
                        HandleTab(input);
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
    private void HandleTab(StringBuilder input)
    {
        string partial = input.ToString();

        string? match = FindBuiltinMatch(partial)
                        ?? fetcher.FirstThatStartsWithInPathAsync(partial).GetAwaiter().GetResult();

        if (!string.IsNullOrWhiteSpace(match))
            AutoComplete(input, match);
        else
            Console.Write('\x07');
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
    /// Returns the first builtin command name that starts with <paramref name="partial"/>,
    /// or <see langword="null"/> when no builtin matches.
    /// </summary>
    /// <param name="partial">The user input so far.</param>
    /// <returns>The matched builtin name, or <see langword="null"/>.</returns>
    private static string? FindBuiltinMatch(string partial)
    {
        return Builtins.FirstOrDefault(name => name.StartsWith(partial, StringComparison.Ordinal));
    }

    /// <summary>
    /// Replaces the current console input with the completed command followed by a space.
    /// </summary>
    /// <param name="input">The current input buffer — cleared and replaced.</param>
    /// <param name="command">The fully completed command name.</param>
    private static void AutoComplete(StringBuilder input, string command)
    {
        // Erase current input from console
        Console.Write(new string('\b', input.Length) + new string(' ', input.Length) + new string('\b', input.Length));
        input.Clear();
        input.Append(command);
        input.Append(' ');
        Console.Write(input);
    }
}

