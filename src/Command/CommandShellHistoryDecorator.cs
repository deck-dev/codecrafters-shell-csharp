using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;
using JetBrains.Annotations;

namespace Codecrafters.Shell.Command;

/// <summary>
///     Decorator for <see cref="IShellCommand" /> that publishes a
///     <see cref="HistoryEntry" /> after each execution, recording the command
///     in the shell history. Registered via Scrutor's
///     <c>Decorate&lt;IShellCommand, CommandShellHistoryWrapper&gt;()</c>.
/// </summary>
[UsedImplicitly]
public sealed class CommandShellHistoryDecorator(
    CommandHistory history,
    IShellCommand shellCommand) : IShellCommand
{
    /// <inheritdoc />
    public string? CommandName => shellCommand.CommandName;

    /// <inheritdoc />
    public async Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        history.Publish(new HistoryEntry(command.CommandName, command.Arguments));
        var response = await shellCommand.ExecuteAsync(command, pipedInput, token);
        return response;
    }
}