using Codecrafters.Shell.Exceptions;
using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

public sealed class HistoryShellCommand(CommandHistory history) : IShellCommand
{
    public string CommandName => "history";
    
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        int numEntries = -1;
        if (command.Arguments.Count != 0 && !int.TryParse(command.Arguments.First(), out numEntries))
            throw new ShellCommandException("Invalid number of arguments. Usage: history <numEntries>");
        
        string result = string.Join(
            Environment.NewLine,
            history.GetLastEntries(numEntries).Select((entry, i) =>
            {
                string row = $"    {entry.Stringify(true)}";
                return row;
            }));
        return Task.FromResult(new CommandOutput(result + Environment.NewLine));
    }
}