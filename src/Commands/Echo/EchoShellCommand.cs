using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Commands.Echo;

/// <summary>
///     Shell command handler for <c>echo</c>. Outputs its arguments joined by spaces,
///     or passes through piped input when present.
/// </summary>
public sealed class EchoShellCommand : IShellCommand, IBuiltInCommand
{
    /// <inheritdoc />
    public string CommandName => "echo";

    /// <inheritdoc />
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        string message = pipedInput ?? string.Join(" ", command.Arguments);
        string stdout = string.IsNullOrWhiteSpace(message) ? string.Empty : $"{message}\n";
        return Task.FromResult(new CommandOutput(stdout));
    }
}