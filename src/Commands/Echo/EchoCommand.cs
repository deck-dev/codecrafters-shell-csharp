// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Echo;

public sealed class EchoCommand : ICommand<EchoRequest, string>
{
    /// <summary>
    /// Writes the provided message to standard output.
    /// </summary>
    /// <param name="request">The command request containing the message.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A completed task.</returns>
    public Task<string> ExecuteAsync(EchoRequest request, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(string.IsNullOrWhiteSpace(request.Message)
            ? string.Empty 
            : $"{request.Message}\n");
    }
}