using Codecrafters.Shell.Exceptions;
using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

public sealed class HistoryShellCommand(CommandHistory history) : IShellCommand
{
    public string CommandName => "history";
    
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        if(!int.TryParse(command.Arguments.FirstOrDefault(), out int numEntries))
            throw new ShellCommandException("Invalid number of arguments. Usage: history <numEntries>");
        
        string result = string.Join(
            Environment.NewLine,
            history.Entries.TakeLast(numEntries).Select((entry, i) =>
            {
                string args = entry.Arguments != null ? " " + string.Join(" ", entry.Arguments) : "";
                string row = $"   {i + 1 + numEntries} {entry.CommandName}{args}";
                return row;
            }));
        return Task.FromResult(new CommandOutput(result + Environment.NewLine));
    }
}