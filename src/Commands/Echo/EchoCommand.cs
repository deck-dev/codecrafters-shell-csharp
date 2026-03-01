using System.Text;
using Codecrafters.Shell.Commands.Abstractions;

namespace Codecrafters.Shell.Commands.Echo;

public sealed class EchoCommand : ICommand<EchoRequest>
{
    /// <summary>
    /// Writes the provided message to standard output.
    /// </summary>
    /// <param name="request">The command request containing the message.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task ExecuteAsync(EchoRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            return Task.CompletedTask;

        // Build a simple lexer to handle quoted strings and whitespace
        var lexer = new EchoLexer(request.Message);
        var tokens = lexer.Tokenize();
        Console.WriteLine(string.Join("", tokens));

        return Task.CompletedTask;
    }

    private class EchoLexer(string input)
    {
        private const char Apostrophe = '\'';
        
        private int _position;

        public IEnumerable<string> Tokenize()
        {
            List<string> tokens = [];
            var currentToken = new StringBuilder();
            bool inQuotes = false;

            while (!IsAtEnd())
            {
                char currentChar = Next();
                switch (currentChar)
                {
                    case Apostrophe:
                        if (Peek() == Apostrophe)
                        {
                            // Regular ' character, not a quote delimiter
                            currentToken.Append(Apostrophe);
                            _position++;
                            break;
                        }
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
                    case '\r':
                    case '\n':
                        if (inQuotes)
                        {
                            currentToken.Append(currentChar);
                        }
                        else
                        {
                            SkipWhitespace();
                            currentToken.Append(' ');
                        }
                        break;
                    default:
                        currentToken.Append(currentChar);
                        break;
                }
            }

            return tokens;
        }

        private void SkipWhitespace()
        {
            while (char.IsWhiteSpace(Next()));
        }

        private char Next()
        {
            if (IsAtEnd())
                return '\0';
            char c = input[_position++];
            return c;
        }

        private char Peek()
        {
            return IsAtEnd() ? '\0' : input[_position + 1];
        }
        
        private bool IsAtEnd() => _position >= input.Length;
    }
}