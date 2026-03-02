using Codecrafters.Shell.Parser.Exceptions;

namespace Codecrafters.Shell.Parser;

public sealed class PromptParser
{
    private int _current;
    private List<Token> _tokens = [];

    public Prompt Parse(IEnumerable<Token> tokens)
    {
        _current = 0;
        _tokens = tokens.ToList();

        // Command
        if (!Match(TokenType.String))
            throw new PromptParserException($"Expected string but got '{Previous().Type}'");
        string commandName = Previous().Lexeme;

        // Arguments
        var arguments = new List<string>();
        while (Match(TokenType.String))
            arguments.Add(Previous().Lexeme);

        // Input redirection
        string? inputRedirection = null;
        if (Match(TokenType.Redirect) && Match(TokenType.String))
            inputRedirection = Previous().Lexeme;
        
        // End of command
        if (!Match(TokenType.Eof))
            throw new PromptParserException($"Expected end of command but got '{Peek()}'");

        return new Prompt(commandName, arguments, inputRedirection);
    }


    private bool Match(TokenType command)
    {
        if (Peek() != command)
            return false;
        _ = Advance();
        return true;
    }

    private Token Previous()
    {
        return _tokens[_current - 1];
    }

    private TokenType Peek()
    {
        return IsAtEnd() ? TokenType.Eof : _tokens[_current].Type;
    }

    private bool IsAtEnd()
    {
        return _current >= _tokens.Count;
    }

    private Token Advance()
    {
        return _tokens[_current++];
    }
}