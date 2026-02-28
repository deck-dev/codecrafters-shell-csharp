using Codecrafters.Shell.Commands;

namespace Codecrafters.Shell;

internal static class Program
{
    private static async Task Main()
    {
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        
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
            string? promptWithoutCommand = prompt?.Skip(command.Length).ToString()?.Trim();
            
            // Handle command
            switch (command)
            {
                case CommandNames.Type:
                {
                    var req = new TypeRequest(promptWithoutCommand);
                    var cmd = new TypeCommand();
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
                    await cts.CancelAsync();
                    break;
                default:
                    Console.WriteLine($"{prompt}: command not found");
                    break;
            }
        }
    }
}