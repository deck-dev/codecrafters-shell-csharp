using Codecrafters.Shell.Parser;
using Microsoft.Extensions.Hosting;

namespace Codecrafters.Shell.Commands.Exit;

/// <summary>
///     Shell command handler for <c>exit</c>. Signals the shell to terminate by
///     returning <see cref="CommandOutput.IsTerminating" /> = <c>true</c> and stopping
///     the application host.
/// </summary>
public sealed class ExitShellCommand(IHostApplicationLifetime lifetime) : IShellCommand, IBuiltInCommand
{
    /// <inheritdoc />
    public string CommandName => "exit";

    /// <inheritdoc />
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        lifetime.StopApplication();
        return Task.FromResult(new CommandOutput(IsTerminating: true));
    }
}