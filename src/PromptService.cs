// File documentation: part of the Codecrafters.Shell implementation.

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
using Codecrafters.Shell.Services;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell;

public sealed class PromptService(
    PromptInputReader promptInputReader,
    CommandMediator commandMediator) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
            try
            {
                // Wait for user input
                Console.Write("$ ");
                string input = await promptInputReader.ReadAsync(token);

                // Use a prompt lexer to get tokens from the input
                var lexer = new PromptLexer();
                var tokens = lexer.Tokenize(input).ToList();

                // Use a prompt parser to get a request from the tokens
                var parser = new PromptParser();
                var prompt = parser.Parse(tokens);

                // Handle commands
                foreach(var command in prompt.Commands)
                {
                    switch (command.CommandName)
                    {
                        case CommandNames.Type:
                        {
                            if (command.Arguments.Count == 1)
                            {
                                var request = new TypeRequest(command.Arguments.First());
                                await commandMediator.ExecuteWithOutputRedirectionAsync(request, command, token)
                                    .ConfigureAwait(false);
                                break;
                            }

                            Console.WriteLine("type command only accepts one argument");
                            break;
                        }
                        case CommandNames.Echo:
                        {
                            var request = new EchoRequest(string.Join(" ", command.Arguments));
                            await commandMediator.ExecuteWithOutputRedirectionAsync(request, command, token)
                                .ConfigureAwait(false);
                            break;
                        }
                        case CommandNames.Pwd:
                        {
                            var request = new PwdRequest();
                            await commandMediator.ExecuteWithOutputRedirectionAsync(request, command, token)
                                .ConfigureAwait(false);
                            break;
                        }
                        case CommandNames.Cd:
                        {
                            var request = new CdRequest(string.Join(" ", command.Arguments));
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
                            var request = new ExternalRequest(command.CommandName, command.Arguments,
                                command.RedirectionChannel);
                            await commandMediator.ExecuteWithOutputAndErrorRedirectionAsync(request, command, token)
                                .ConfigureAwait(false);
                            break;
                        }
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
}
