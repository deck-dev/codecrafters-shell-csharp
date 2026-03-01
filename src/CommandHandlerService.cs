using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell;

internal sealed class CommandHandlerService(CommandRepository commandRepository) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            // Wait for user input
            Console.Write("$ ");
            string? prompt = Console.ReadLine();
            
            // Extract the command from the prompt
            string? command = prompt?.Split(' ').FirstOrDefault();
            if (string.IsNullOrWhiteSpace(command))
            {
                Console.WriteLine($"{prompt}: command not found");
                continue;
            }
            
            // Get the part of the prompt after the command for use in command handling
            string? promptWithoutCommand = prompt?[(command.Length)..]?.TrimStart();
            
            // Handle command
            switch (command)
            {
                case CommandNames.Type:
                {
                    var req = new TypeRequest(promptWithoutCommand);
                    var cmd = new TypeCommand(commandRepository);
                    await cmd.ExecuteAsync(req, token);
                    break;
                }
                case CommandNames.Echo:
                {
                    var req = new EchoRequest(promptWithoutCommand);
                    var cmd = new EchoCommand();
                    await cmd.ExecuteAsync(req, token);
                    break;
                }
                case CommandNames.Exit:
                    await StopAsync(token).ConfigureAwait(false);
                    break;
                default:
                    Console.WriteLine($"{prompt}: command not found");
                    break;
            }
        }
    }
}