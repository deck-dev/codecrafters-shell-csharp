namespace Codecrafters.Shell.Parser.Exceptions;

/// <summary>
///     Thrown by <see cref="PromptLexer" /> when the input contains invalid
///     or unexpected character sequences (e.g. unterminated string literals).
/// </summary>
internal class PromptLexerException(string message) : Exception(message);