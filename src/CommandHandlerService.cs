using System.Diagnostics;
using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Commands.Abstractions;
using Codecrafters.Shell.Commands.Cd;
using Codecrafters.Shell.Commands.Echo;
using Codecrafters.Shell.Commands.Pwd;
using Codecrafters.Shell.Commands.Type;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell;

internal sealed class CommandHandlerService(
    IHostApplicationLifetime applicationLifetime,
    CommandMediator commandMediator,
    CommandFetcher commandFetcher) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                // Wait for user input
                Console.Write("$ ");
                string? prompt = Console.ReadLine();

                // Extract the command from the prompt
                string? commandName = prompt?.Split(' ').FirstOrDefault();
                if (string.IsNullOrWhiteSpace(commandName))
                {
                    Console.WriteLine($"{prompt}: command not found");
                    continue;
                }

                // Get the part of the prompt after the command for use in command handling
                string? promptWithoutCommand = prompt?[commandName.Length..]?.TrimStart();
                
                // Build a simple lexer to handle quoted strings and whitespace
                var lexer = new PromptLexer(promptWithoutCommand);
                var tokens = lexer.Tokenize();
                promptWithoutCommand = string.Join("", tokens);    
                
                // Handle command
                switch (commandName)
                {
                    case CommandNames.Type:
                    {
                        var request = new TypeRequest(promptWithoutCommand);
                        _ = commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Echo:
                    {
                        var request = new EchoRequest(promptWithoutCommand);
                        _ = commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Pwd:
                    {
                        var request = new PwdRequest();
                        _ = commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Cd:
                    {
                        if(string.IsNullOrWhiteSpace(promptWithoutCommand))
                        {
                            Console.WriteLine("Usage: cd <path>");
                            break;
                        }
                        var request = new CdRequest(promptWithoutCommand);
                        _ = commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Exit:
                        await StopAsync(token).ConfigureAwait(false);
                        applicationLifetime.StopApplication();
                        break;
                    default:
                        string? filePath = await commandFetcher.FirstOrDefaultInPathAsync(commandName, token)
                            .ConfigureAwait(false);
                        if (filePath is null)
                        {
                            Console.WriteLine($"{prompt}: command not found");
                            break;
                        }
                        var p = Process.Start(Path.GetFileName(filePath), promptWithoutCommand ?? string.Empty);
                        await p.WaitForExitAsync(token).ConfigureAwait(false);
                        p.Dispose();
                        break;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error executing command: {e.Message}");
            }
        }
    }
}