using System.Text;

namespace Codecrafters.Shell;

public sealed class PromptLexer(string? input)
{
    private const char BackSlash = '\\';
    private const char Apostrophe = '\'';
    private const char DoubleQuotes = '"';

    private readonly StringBuilder _currentToken = new();
    private readonly List<string> _tokens = [];
    private int _position;

    public IEnumerable<string> Tokenize()
    {
        if (string.IsNullOrWhiteSpace(input))
            return [];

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
                case DoubleQuotes:
                    // Next character is also an apostrophe, bypass then
                    if (Match(DoubleQuotes))
                        break;
                    AddString(DoubleQuotes);
                    break;
                case ' ':
                case '\t':
                    SkipWhitespace();
                    AddToken();
                    break;
                default:
                    _currentToken.Append(currentChar);
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(_currentToken.ToString()))
            _tokens.Add(_currentToken.ToString());
        return _tokens;
    }

    private void AddString(char delimiter)
    {
        while (true)
        {
            if (IsAtEnd())
                throw new InvalidOperationException("Unterminated string literal");

            // Special escape handling for backslash
            if (Peek() == BackSlash)
            {
                char c = PeekNext();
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

    private void AddToken()
    {
        string token = _currentToken.ToString();
        if (string.IsNullOrWhiteSpace(token))
            return;
        _tokens.Add(token);
        _currentToken.Clear();
    }

    private char Advance() => input![_position++];

    private char Peek() => IsAtEnd() ? '\0' : input![_position];

    private char PeekNext() => _position + 1 >= input!.Length ? '\0' : input![_position + 1];
    
    private bool Match(char c)
    {
        if(Peek() != c)
            return false;
        _position++;
        return true;
    }

    private bool IsAtEnd() =>  _position >= input!.Length;
}