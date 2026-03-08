namespace Codecrafters.Shell.Parser;

/// <summary>
///     A single lexical token produced by <see cref="PromptLexer" />.
/// </summary>
/// <param name="Type">The category of this token (word, redirection operator, pipe, etc.).</param>
/// <param name="Lexeme">The raw text that was consumed to produce this token.</param>
public sealed record Token(TokenType Type, string Lexeme);