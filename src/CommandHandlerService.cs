using System.Diagnostics;
using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Commands.Abstractions;
using Codecrafters.Shell.Commands.Echo;
using Codecrafters.Shell.Commands.Type;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell;

internal sealed class CommandHandlerService(
    IHostApplicationLifetime applicationLifetime,
    CommandMediator commandMediator,
    CommandRepository commandRepository) : BackgroundService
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
            string? promptWithoutCommand = prompt?[command.Length..]?.TrimStart();

            // Handle command
            switch (command)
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
                case CommandNames.Exit:
                    await StopAsync(token).ConfigureAwait(false);
                    applicationLifetime.StopApplication();
                    break;
                default:
                    string? cmd = await commandRepository.FirstOrDefaultInPathAsync(command, token).ConfigureAwait(false);
                    if (cmd is null)
                    {
                        Console.WriteLine($"{prompt}: command not found");
                        break;
                    }
                    Process.Start(cmd, promptWithoutCommand ?? string.Empty);
                    break;
            }
        }
    }
}