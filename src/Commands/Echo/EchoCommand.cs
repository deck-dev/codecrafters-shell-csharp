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
        
        string msg = string.Empty;
        if(request.Message.StartsWith('\u0027'))
        {
            // Remove single quotes from the message to prevent potential issues with command parsing or output formatting.
            // But if you find sequential single quotes, you should not remove them, because they are used to escape single quotes in the message.
            msg = request.Message.Replace("''", "\0").Replace("'", "").Replace("\0", "'");
        }
        else
        {
            // Compact spaces in the message to a single space to ensure consistent output formatting, especially when the input may contain multiple consecutive spaces.
            msg = string.Join(' ', request.Message.Split([' '], StringSplitOptions.RemoveEmptyEntries));
        }


        Console.WriteLine(msg);
        return Task.CompletedTask;
    }
}