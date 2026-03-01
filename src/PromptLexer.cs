using System.Text;

namespace Codecrafters.Shell;

public sealed class PromptLexer(string? input)
{
    private const char Apostrophe = '\'';
        
    private int _position;

    public IEnumerable<string> Tokenize()
    {
        if (string.IsNullOrWhiteSpace(input))
            return [];
        
        List<string> tokens = [];
        var currentToken = new StringBuilder();
        bool inQuotes = false;

        while (!IsAtEnd())
        {
            char currentChar = Next();
            switch (currentChar)
            {
                case Apostrophe:
                    // Toggle inQuotes state
                    inQuotes = !inQuotes;
                    if (!inQuotes)
                    {
                        tokens.Add(currentToken.ToString());
                        currentToken.Clear();
                    }
                    break;
                case ' ':
                case '\t':
                    if (!inQuotes)
                        SkipWhitespace();
                    currentToken.Append(currentChar);
                    break;
                default:
                    currentToken.Append(currentChar);
                    break;
            }
        }
            
        if(!string.IsNullOrWhiteSpace(currentToken.ToString()))
            tokens.Add(currentToken.ToString());
        return tokens;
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

    private char Next()
    {
        if (IsAtEnd())
            return '\0';
        char c = input[_position++];
        return c;
    }

    private char Peek() => IsAtEnd() ? '\0' : input[_position];

    private bool IsAtEnd() => _position >= input.Length;
}