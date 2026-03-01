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
        
        Console.WriteLine(string.Join("", request.Message));

        return Task.CompletedTask;
    }
}