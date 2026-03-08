using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

public sealed class HistoryShellCommand(CommandHistory history) : IShellCommand
{
    public string CommandName => "history";
    
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        string result = string.Join(
            Environment.NewLine,
            history.Entries.Select((entry, i) => $"\t{i + 1} {entry.CommandName}"));
        return Task.FromResult(new CommandOutput(result + Environment.NewLine));
    }
}