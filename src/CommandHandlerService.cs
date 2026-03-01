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
                string? prompt = Console.ReadLine()?.TrimStart();

                // Build a simple lexer to handle quoted strings and whitespace
                var lexer = new PromptLexer(prompt);
                var tokens = lexer.Tokenize().ToList();  
                
                if(tokens.Count == 0)
                    throw new InvalidOperationException("No command entered.");
                
                string commandName = tokens.FirstOrDefault() ?? string.Empty;
                var arguments = tokens.Skip(1).ToList();
                
                // Extract the command from the prompt
                if (string.IsNullOrWhiteSpace(commandName))
                {
                    Console.WriteLine($"{prompt}: command not found");
                    continue;
                }
                
                // Handle command
                switch (commandName)
                {
                    case CommandNames.Type:
                    {
                        if(arguments.Count > 1)
                        {
                            Console.WriteLine("Usage: type <command>");
                            break;
                        }
                        var request = new TypeRequest(arguments.FirstOrDefault());
                        _ = commandMediator.ExecuteAsync(request, token).ConfigureAwait(false);
                        break;
                    }
                    case CommandNames.Echo:
                    {
                        string joinedArgs = string.Join(" ", arguments);
                        var request = new EchoRequest(joinedArgs);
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
                        string joinedArgs = string.Join(" ", arguments);
                        if(string.IsNullOrWhiteSpace(joinedArgs))
                        {
                            Console.WriteLine("Usage: cd <path>");
                            break;
                        }
                        var request = new CdRequest(joinedArgs);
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
                        await ExecuteProgramAsync(filePath, arguments, token);
                        break;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error executing command: {e.Message}");
            }
        }
    }

    private static async Task ExecuteProgramAsync(string filePath, IEnumerable<string>? arguments, CancellationToken token)
    {
        var p = Process.Start(Path.GetFileName(filePath), arguments ?? []);
        await p.WaitForExitAsync(token).ConfigureAwait(false);
        p.Dispose();
    }
}