// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell.Commands.Exit;

public sealed class ExitCommand(
    IHostApplicationLifetime applicationLifetime) : ICommand<ExitRequest>
{
    public Task ExecuteAsync(ExitRequest request, CancellationToken token)
    {
        applicationLifetime.StopApplication();
        return Task.CompletedTask;
    }
}