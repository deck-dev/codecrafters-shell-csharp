using Codecrafters.Shell.Extensions;
using Codecrafters.Shell.Parser;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Commands.Type;

/// <summary>
///     Shell command handler for <c>type</c>. Reports whether a command is a shell
///     builtin or an external executable found in PATH.
///     Uses <see cref="IServiceProvider" /> to lazily resolve sibling
///     <see cref="IShellCommand" /> registrations, avoiding a circular dependency.
/// </summary>
public sealed class TypeShellCommand(
    IServiceProvider serviceProvider,
    ExternalCommandFetcher externalCommandFetcher) : IShellCommand, IBuiltInCommand
{
    /// <inheritdoc />
    public string CommandName => "type";

    /// <inheritdoc />
    public async Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        if (command.Arguments.Count != 1)
            return new CommandOutput(Stderr: "type command only accepts one argument\n");

        string name = command.Arguments.First();

        var builtins = serviceProvider.GetServices<IShellCommand>().GetBuiltInCommandNames();
        bool isBuiltin = builtins.Any(c => c.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (isBuiltin)
            return new CommandOutput($"{name} is a shell builtin\n");

        string? fullPath = await externalCommandFetcher
            .FirstThatMatchAsync(name, token)
            .ConfigureAwait(false);

        return string.IsNullOrWhiteSpace(fullPath)
            ? new CommandOutput($"{name}: not found\n")
            : new CommandOutput($"{name} is {fullPath}\n");
    }
}