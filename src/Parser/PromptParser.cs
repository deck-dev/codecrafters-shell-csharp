// File documentation: part of the Codecrafters.Shell implementation.

using Codecrafters.Shell.Parser.Exceptions;

namespace Codecrafters.Shell.Parser;

/// <summary>
///     Recursive-descent parser that transforms a flat list of <see cref="Token" />s
///     (produced by <see cref="PromptLexer" />) into a <see cref="Parser.Prompt" /> AST.
///     <para>
///         The recognized grammar is:
///         <code>
/// Prompt        → Pipeline Eof
/// 
/// Pipeline      → CommandCall ('|' CommandCall)*
/// 
/// CommandCall   → Word Word* Redirection*
/// 
/// Redirection   → RedirectOutput Word
///               | AppendOutput  Word
///               | RedirectError Word
///               | AppendError   Word
/// </code>
///     </para>
/// </summary>
public sealed class PromptParser
{
    private int _current;
    private Prompt _prompt = new();
    private List<Token> _tokens = [];

    /// <summary>
    ///     Parses the given token sequence into a <see cref="Parser.Prompt" /> AST.
    /// </summary>
    /// <param name="tokens">
    ///     The tokens produced by <see cref="PromptLexer.Tokenize" />. Must end with
    ///     a <see cref="TokenType.Eof" /> token.
    /// </param>
    /// <returns>A fully parsed <see cref="Parser.Prompt" /> instance.</returns>
    /// <exception cref="PromptParserException">
    ///     Thrown when the token stream does not conform to the grammar.
    /// </exception>
    public Prompt Parse(IEnumerable<Token> tokens)
    {
        _current = 0;
        _tokens = tokens.ToList();
        _prompt = new Prompt();
        return Prompt();
    }

    /// <summary>
    ///     <c>Prompt → Pipeline Eof</c>
    ///     <para>
    ///         Top-level rule. Delegates to <see cref="Pipeline" />, then expects
    ///         the <see cref="TokenType.Eof" /> sentinel.
    ///     </para>
    /// </summary>
    /// <returns>The completed <see cref="Parser.Prompt" /> AST.</returns>
    /// <exception cref="PromptParserException">
    ///     Thrown when tokens remain after the pipeline has been parsed.
    /// </exception>
    private Prompt Prompt()
    {
        Pipeline();
        return !Match(TokenType.Eof)
            ? throw new PromptParserException("Expected end of prompt.")
            : _prompt;
    }

    /// <summary>
    ///     <c>Pipeline → CommandCall ('|' CommandCall)*</c>
    ///     <para>Parses one or more commands separated by pipe (<c>|</c>) tokens.</para>
    /// </summary>
    private void Pipeline()
    {
        CommandCall();
        while (Match(TokenType.Pipe)) CommandCall();
    }

    /// <summary>
    ///     <c>CommandCall → Word Word* Redirection*</c>
    ///     <para>
    ///         Parses a single command invocation: the first <see cref="TokenType.Word" />
    ///         becomes the command name, subsequent words become positional arguments,
    ///         and any trailing redirection operators are attached to the command.
    ///     </para>
    /// </summary>
    /// <exception cref="PromptParserException">
    ///     Thrown when the current token is not a <see cref="TokenType.Word" />.
    /// </exception>
    private void CommandCall()
    {
        if (!Match(TokenType.Word))
            throw new PromptParserException($"Expected command as string but got '{Previous().Type}'.");

        var commandCall = new CommandCall(Previous().Lexeme);
        while (Match(TokenType.Word))
            commandCall.AddArgument(Previous().Lexeme);

        if (Match(TokenType.RedirectError, TokenType.RedirectOutput, TokenType.AppendError, TokenType.AppendOutput))
        {
            var redirection = Previous().Type;
            if (Match(TokenType.Word))
                commandCall.SetRedirection(redirection, Previous().Lexeme);
        }

        _prompt.AddCommand(commandCall);
    }

    /// <summary>
    ///     Checks whether the current token matches any of the given <paramref name="types" />.
    ///     If a match is found the token is consumed (the cursor advances).
    /// </summary>
    /// <param name="types">The token types to test against.</param>
    /// <returns><c>true</c> if the current token matched and was consumed; otherwise <c>false</c>.</returns>
    private bool Match(params TokenType[] types)
    {
        foreach (var type in types)
        {
            if (Peek() != type)
                continue;
            _ = Advance();
            return true;
        }

        return false;
    }

    /// <summary>
    ///     Returns the most recently consumed token (the token immediately before
    ///     the current cursor position).
    /// </summary>
    private Token Previous()
    {
        return _tokens[_current - 1];
    }

    /// <summary>
    ///     Returns the <see cref="TokenType" /> of the current token without consuming it.
    ///     Returns <see cref="TokenType.Eof" /> when the cursor is past the end.
    /// </summary>
    private TokenType Peek()
    {
        return IsAtEnd() ? TokenType.Eof : _tokens[_current].Type;
    }

    /// <summary>
    ///     Returns <c>true</c> when the cursor has moved past the last token.
    /// </summary>
    private bool IsAtEnd()
    {
        return _current >= _tokens.Count;
    }

    /// <summary>
    ///     Consumes and returns the current token, advancing the cursor by one position.
    /// </summary>
    private Token Advance()
    {
        return _tokens[_current++];
    }
}