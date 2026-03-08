namespace Codecrafters.Shell.Parser.Exceptions;

/// <summary>
///     Thrown by <see cref="PromptParser" /> when the token stream does not
///     conform to the expected grammar (e.g. missing command after a pipe).
/// </summary>
/// <param name="message">A human-readable description of the parse error.</param>
public class PromptParserException(string message) : Exception(message);