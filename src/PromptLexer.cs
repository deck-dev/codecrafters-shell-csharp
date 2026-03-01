using System.Text;

namespace Codecrafters.Shell;

public sealed class PromptLexer(string? input)
{
    private const char Apostrophe = '\'';
        
    private readonly StringBuilder _currentToken = new();
    private readonly List<string> _tokens = [];
    private int _position;

    public IEnumerable<string> Tokenize()
    {
        if (string.IsNullOrWhiteSpace(input))
            return [];
        
        _tokens.Clear();
        _currentToken.Clear();
        bool inQuotes = false;

        while (!IsAtEnd())
        {
            char currentChar = Next();
            switch (currentChar)
            {
                case Apostrophe:
                    // Next character is also an apostrophe, bypass then
                    if (Match(Apostrophe))
                        break;
                    
                    // Toggle inQuotes state
                    inQuotes = !inQuotes;
                    if (!inQuotes)
                        AddToken();
                    break;
                case ' ':
                case '\t':
                    if (!inQuotes)
                    {
                        SkipWhitespace();
                        AddToken();
                        break;
                    }
                    _currentToken.Append(currentChar);
                    break;
                default:
                    _currentToken.Append(currentChar);
                    break;
            }
        }
            
        if(!string.IsNullOrWhiteSpace(_currentToken.ToString()))
            _tokens.Add(_currentToken.ToString());
        return _tokens;
    }
    
    private void SkipWhitespace()
    {
        while (!IsAtEnd())
        {
            if (!char.IsWhiteSpace(Peek()))
                break;
            _ = Next();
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
    
    private bool Match(char next)
    {
        if (Peek() != next)
            return false;
        _ = Next();
        return true;
    }
    
    private char Next()
    {
        if (IsAtEnd())
            return '\0';
        char c = input![_position++];
        return c;
    }

    private char Peek() => IsAtEnd() ? '\0' : input![_position];

    private bool IsAtEnd() => _position >= input!.Length;
}