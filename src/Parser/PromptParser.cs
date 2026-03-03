// File documentation: part of the Codecrafters.Shell implementation.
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
        string? textToRedirect = null;
        var redirectionIO = RedirectionChannel.Output;
        bool append = false;
        if (Match(TokenType.RedirectOutput, TokenType.RedirectError))
        {
            redirectionIO = Previous().Type == TokenType.RedirectOutput 
                ? RedirectionChannel.Output 
                : RedirectionChannel.Error;
            if (Match(TokenType.String))
                textToRedirect = Previous().Lexeme;
            
        } else if (Match(TokenType.AppendOutput, TokenType.AppendError))
        {
            redirectionIO = Previous().Type == TokenType.AppendOutput 
                ? RedirectionChannel.Output 
                : RedirectionChannel.Error;
            append = true;
            if (Match(TokenType.String))
                textToRedirect = Previous().Lexeme;
        }
        
        // End of command
        return !Match(TokenType.Eof) 
            ? throw new PromptParserException($"Expected end of command but got '{Peek()}'") 
            : new Prompt(commandName, arguments, redirectionIO, textToRedirect, append);
    }


    private bool Match(params TokenType[] commands)
    {
        foreach (var command  in commands)
        {
            if (Peek() != command)
                continue;
            _ = Advance();
            return true;
        }
        return false;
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