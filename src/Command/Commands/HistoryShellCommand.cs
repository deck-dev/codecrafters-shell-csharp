using Codecrafters.Shell.Exceptions;
using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

public sealed class HistoryShellCommand(CommandHistory history) : IShellCommand
{
    public string CommandName => "history";
    
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        string? numPar = command.Arguments.FirstOrDefault(x => int.TryParse(x, out _));
        int numEntries = numPar is not null ? int.Parse(numPar) : -1;
        
        if (command.Arguments.Any(arg => arg.Equals("-r")))
            return Task.FromResult(new CommandOutput());
        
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