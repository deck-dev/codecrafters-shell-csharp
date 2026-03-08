using System.Text;
using Codecrafters.Shell.Parser.Exceptions;

namespace Codecrafters.Shell.Parser;

/// <summary>
///     Scans a raw input string and produces a flat sequence of <see cref="Token" />s.
///     Handles backslash escapes, single-quoted and double-quoted strings,
///     redirection operators (<c>&gt;</c>, <c>&gt;&gt;</c>, <c>2&gt;</c>, <c>2&gt;&gt;</c>),
///     the pipe operator (<c>|</c>), and whitespace-delimited words.
/// </summary>
public sealed class PromptLexer
{
    private const char BackSlash = '\\';
    private const char Apostrophe = '\'';
    private const char DoubleQuotes = '"';
    private const char Greater = '>';
    private const char Pipe = '|';

    private readonly StringBuilder _currentToken = new();
    private readonly List<Token> _tokens = [];
    private int _current;
    private string _input = string.Empty;

    /// <summary>
    ///     Tokenises the given <paramref name="input" /> string.
    /// </summary>
    /// <param name="input">The raw shell input line.</param>
    /// <returns>
    ///     An ordered sequence of <see cref="Token" />s ending with a
    ///     <see cref="TokenType.Eof" /> sentinel.
    ///     Returns an empty sequence when <paramref name="input" /> is null or whitespace.
    /// </returns>
    /// <exception cref="PromptLexerException">
    ///     Thrown on unterminated string literals or empty lexemes.
    /// </exception>
    public IEnumerable<Token> Tokenize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return [];
        _input = input;

        _current = 0;
        _tokens.Clear();
        _currentToken.Clear();

        while (!IsAtEnd())
        {
            char currentChar = Advance();
            switch (currentChar)
            {
                case BackSlash:
                    // Next character is escaped, add it directly
                    if (IsAtEnd())
                        throw new InvalidOperationException("Trailing backslash in input");
                    _ = Advance();
                    Append();
                    break;
                case Apostrophe:
                    // Next character is also an apostrophe, bypass then
                    if (Match(Apostrophe))
                        break;
                    AddString(Apostrophe);
                    break;
                case Pipe:
                    Append();
                    AddToken(TokenType.Pipe);
                    break;
                case '1':
                    if (Match(Greater))
                    {
                        Append();
                        Redirection(TokenType.RedirectOutput, TokenType.AppendOutput);
                    }
                    else
                    {
                        Append();
                    }

                    break;
                case '2':
                    if (Match(Greater))
                    {
                        Append();
                        Redirection(TokenType.RedirectError, TokenType.AppendError);
                    }
                    else
                    {
                        Append();
                    }

                    break;
                case Greater:
                    Redirection(TokenType.RedirectOutput, TokenType.AppendOutput);
                    break;
                case DoubleQuotes:
                    // Next character is also an apostrophe, bypass then
                    if (Match(DoubleQuotes))
                        break;
                    AddString(DoubleQuotes);
                    break;
                case ' ':
                case '\t':
                    SkipWhitespace();
                    if (_currentToken.Length > 0)
                        AddToken();
                    break;
                default:
                    Append();
                    break;
            }
        }

        AddToken();

        // Add EOF token at the end
        AddToken(TokenType.Eof);
        return _tokens;
    }

    private void AddString(char delimiter)
    {
        while (true)
        {
            if (IsAtEnd())
                throw new PromptLexerException("Unterminated string literal");

            // Special escape handling for backslash
            if (delimiter == DoubleQuotes && Peek() == BackSlash)
                if (Match(BackSlash) || Match(DoubleQuotes))
                {
                    _ = Advance();
                    Append();
                    continue;
                }

            if (Match(delimiter) && !Match(delimiter))
                break;
            _ = Advance();
            Append();
        }
    }

    private void SkipWhitespace()
    {
        while (!IsAtEnd())
        {
            if (!char.IsWhiteSpace(Peek()))
                break;
            _ = Advance();
        }
    }

    private void AddToken(TokenType? type = null)
    {
        type ??= TokenType.Word;
        string lexeme = _currentToken.ToString();

        if (type == TokenType.Eof)
            lexeme = "EOF";

        if (string.IsNullOrWhiteSpace(lexeme))
            throw new PromptLexerException("Lexeme cannot be empty");

        _currentToken.Clear();
        _tokens.Add(new Token(type.Value, lexeme));
    }

    private void Append()
    {
        _currentToken.Append(_input[_current - 1]);
    }

    private bool IsAtEnd()
    {
        return _current >= _input.Length;
    }

    private char Advance()
    {
        return _input[_current++];
    }

    private char Peek()
    {
        return IsAtEnd() ? '\0' : _input[_current];
    }

    private bool Match(char c)
    {
        if (Peek() != c)
            return false;
        _ = Advance();
        return true;
    }

    private void Redirection(TokenType singleRedirectType, TokenType doubleRedirectType)
    {
        Append();
        if (!Match(Greater))
        {
            // Single redirect operator (>, 1>, or 2>)
            AddToken(singleRedirectType);
            return;
        }

        // Double redirect operator (>>, 1>>, or 2>>)
        Append();
        AddToken(doubleRedirectType);
    }
}