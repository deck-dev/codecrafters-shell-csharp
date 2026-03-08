// ReSharper disable CheckNamespace

namespace System;

/// <summary>
///     Console helper methods for the interactive shell (bell, prompt redraw,
///     key mapping, and line clearing).
/// </summary>
public static class ConsoleUtils
{
    /// <summary>
    ///     Emits a bell character to signal that no autocompletion match was found.
    /// </summary>
    public static void RingBell()
    {
        Console.Write('\x07');
    }

    /// <summary>
    ///     Prints a new <c>$ </c> prompt followed by the user's current input,
    ///     used after double-tab to redisplay the command line.
    /// </summary>
    /// <param name="prompt">The current input text to display after the <c>$ </c> prefix.</param>
    public static void WritePrompt(string prompt)
    {
        ClearPrompt(prompt.Length);
        Console.WriteLine();
        Console.Write("$ ");
        Console.Write(prompt);
    }

    /// <summary>
    ///     Converts the last character of <paramref name="text" /> to a
    ///     <see cref="ConsoleKey" /> value. Used to track the most recent key so that
    ///     consecutive Tab presses can be detected.
    /// </summary>
    /// <param name="text">The text whose last character is converted.</param>
    /// <returns>
    ///     The parsed <see cref="ConsoleKey" />, or <see cref="ConsoleKey.None" /> if
    ///     <paramref name="text" /> is empty or the character cannot be mapped.
    /// </returns>
    public static ConsoleKey GetLastKeyOrDefault(string text)
    {
        return Enum.TryParse<ConsoleKey>(char.ToUpper(text.LastOrDefault()).ToString(), out var key)
            ? key
            : ConsoleKey.None;
    }

    /// <summary>
    ///     Erases the current text from the console by writing backspaces over each
    ///     character, overwriting with spaces, then backspacing again. Does not modify
    ///     the <paramref name="length" /> of buffer itself.
    /// </summary>
    /// <param name="length">The current input buffer length that determines how many characters to erase.</param>
    public static void ClearPrompt(int length)
    {
        Console.Write(new string('\b', length) + new string(' ', length) +
                      new string('\b', length));
    }
}