// File documentation: part of the Codecrafters.Shell implementation.
using System.Text;
using Codecrafters.Shell.Parser.Exceptions;

namespace Codecrafters.Shell.Parser;

public sealed class PromptLexer
{
    private const char BackSlash = '\\';
    private const char Apostrophe = '\'';
    private const char DoubleQuotes = '"';
    private const char Redirect = '>';

    private readonly StringBuilder _currentToken = new();
    private readonly List<Token> _tokens = [];
    private int _current;
    private string _input = string.Empty;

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
                    _currentToken.Append(Advance());
                    break;
                case Apostrophe:
                    // Next character is also an apostrophe, bypass then
                    if (Match(Apostrophe))
                        break;
                    AddString(Apostrophe);
                    break;
                case '1':
                    _currentToken.Append(currentChar);
                    if (Match(Redirect))
                    {
                        if (Match(Redirect))
                        {
                            _currentToken.Append(currentChar);
                            AddToken(TokenType.AppendOutput);
                            break;
                        }
                        _currentToken.Append(currentChar);
                        AddToken(TokenType.RedirectOutput);
                    }
                    break;
                case '2':
                    _currentToken.Append(currentChar);
                    if (Match(Redirect))
                    {
                        if (Match(Redirect))
                        {
                            _currentToken.Append(currentChar);
                            AddToken(TokenType.AppendError);
                            break;
                        }
                        _currentToken.Append(currentChar);
                        AddToken(TokenType.RedirectError);
                    }
                    break;
                case Redirect:
                    _currentToken.Append(currentChar);
                    if (Match(Redirect))
                    {
                        _currentToken.Append(currentChar);
                        AddToken(TokenType.AppendOutput);
                        break;
                    }
                    AddToken(TokenType.RedirectOutput);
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
                    if(_currentToken.Length > 0)
                        AddToken();
                    break;
                default:
                    _currentToken.Append(currentChar);
                    break;
            }
        }
        
        AddToken();
        
        // Add EOF token at the end
        _currentToken.Append("EOF");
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
            {
                if (Match(BackSlash) || Match(DoubleQuotes))
                {
                    _currentToken.Append(Advance());
                    continue;
                }
            }

            if (Match(delimiter) && !Match(delimiter))
                break;
            _currentToken.Append(Advance());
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
        type ??= TokenType.String;
        string lexeme =  _currentToken.ToString();
     
        if(string.IsNullOrWhiteSpace(lexeme))
            throw new PromptLexerException("Lexeme cannot be empty");
        
        _currentToken.Clear();
        _tokens.Add(new Token(type.Value, lexeme));
    }
    
    private bool IsAtEnd() =>  _current >= _input.Length;

    private char Advance() => _input[_current++];

    private char Peek() => IsAtEnd() ? '\0' : _input[_current];
    
    private bool Match(char c)
    {
        if(Peek() != c)
            return false;
        _ = Advance();
        return true;
    }
}