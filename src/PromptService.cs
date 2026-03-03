// File documentation: part of the Codecrafters.Shell implementation.

using System.Text;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Commands.Cd;
using Codecrafters.Shell.Commands.Echo;
using Codecrafters.Shell.Commands.Exit;
using Codecrafters.Shell.Commands.External;
using Codecrafters.Shell.Commands.Pwd;
using Codecrafters.Shell.Commands.Type;
using Codecrafters.Shell.Extensions;
using Codecrafters.Shell.Parser;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell;

public sealed class PromptService(
    CommandMediator commandMediator) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
            try
            {
                // Wait for user input
                Console.Write("$ ");
                string input = ReadInput();

                // Use a prompt lexer to get tokens from the input
                var lexer = new PromptLexer();
                var tokens = lexer.Tokenize(input).ToList();

                // Use a prompt parser to get a request from the tokens
                var parser = new PromptParser();
                var prompt = parser.Parse(tokens);

                // Handle command
                switch (prompt.Command)
                {
                    case CommandNames.Type:
                    {
                        if (prompt.Arguments.Count() == 1)
                        {
                            var request = new TypeRequest(prompt.Arguments.First());
                            await commandMediator.ExecuteWithOutputRedirectionAsync(request, prompt, token).ConfigureAwait(false);
                            break;
                        }

                        Console.WriteLine("type command only accepts one argument");
                        break;
                    }
                    case CommandNames.Echo:
                    {
                        var request = new EchoRequest(string.Join(" ", prompt.Arguments));
                        await commandMediator.ExecuteWithOutputRedirectionAsync(request, prompt, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Pwd:
                    {
                        var request = new PwdRequest();
                        await commandMediator.ExecuteWithOutputRedirectionAsync(request, prompt, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Cd:
                    {
                        var request = new CdRequest(string.Join(" ", prompt.Arguments));
                        await commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Exit:
                    {
                        await StopAsync(token).ConfigureAwait(false);
                        var request = new ExitRequest();
                        await commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    default:
                    {
                        var request = new ExternalRequest(prompt.Command, prompt.Arguments, prompt.RedirectionChannel);
                        await commandMediator.ExecuteWithOutputAndErrorRedirectionAsync(request, prompt, token).ConfigureAwait(false);
                        break;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("Command execution cancelled.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error executing command: {ex.Message}");
            }
    }

    /// <summary>
    /// Reads user input character-by-character using <see cref="Console.ReadKey(bool)"/>,
    /// intercepting special keys before they reach the input buffer.
    /// <para>
    /// <b>Tab</b> triggers autocompletion against the known builtin command names.
    /// If the current input is a unique prefix of a command, the input is replaced
    /// with the full command name followed by a space.
    /// </para>
    /// <para>
    /// <b>Backspace</b> removes the last character from the current input.
    /// </para>
    /// <para>
    /// <b>Enter</b> finalizes the input and returns the trimmed result.
    /// </para>
    /// </summary>
    /// <returns>The complete user input line, trimmed of leading whitespace.</returns>
    private static string ReadInput()
    {
        var input = new StringBuilder();

        while (true)
        {
            var keyInfo = Console.ReadKey(intercept: true);

            switch (keyInfo.Key)
            {
                case ConsoleKey.Enter:
                    Console.WriteLine();
                    return input.ToString().TrimStart();

                case ConsoleKey.Backspace:
                    if (input.Length > 0)
                    {
                        input.Remove(input.Length - 1, 1);
                        Console.Write("\b \b");
                    }
                    break;

                case ConsoleKey.Tab:
                    string partial = input.ToString();
                    string[] builtins = [CommandNames.Type, CommandNames.Echo, CommandNames.Pwd, CommandNames.Cd, CommandNames.Exit];
                    string? match = builtins.FirstOrDefault(name => name.StartsWith(partial, StringComparison.OrdinalIgnoreCase));

                    if (!string.IsNullOrWhiteSpace(match))
                    {
                        // Erase current input from console, replace with completed command
                        Console.Write(new string('\b', input.Length) + new string(' ', input.Length) + new string('\b', input.Length));
                        input.Clear();
                        input.Append(match);
                        input.Append(' ');
                        Console.Write(input);
                    }
                    else
                    {
                        Console.Write('\x07'); // Bell character to indicate no match
                    }
                    break;

                default:
                    if (keyInfo.KeyChar != '\0')
                    {
                        input.Append(keyInfo.KeyChar);
                        Console.Write(keyInfo.KeyChar);
                    }
                    break;
            }
        }
    }
}
