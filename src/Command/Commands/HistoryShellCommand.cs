using Codecrafters.Shell.Exceptions;
using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

public sealed class HistoryShellCommand(CommandHistory history) : IShellCommand
{
    public string CommandName => "history";

    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        if (ReadHistoryFromFile(command))
            return Task.FromResult(new CommandOutput());
        
        if (WriteHistoryToFile(command))
            return Task.FromResult(new CommandOutput());

        int numEntries = GetMaxNumberOfEntries(command);

        string result = string.Join(
            Environment.NewLine,
            history.GetLastEntries(numEntries).Select((entry, i) =>
            {
                string row = $"    {entry.Stringify(true)}";
                return row;
            }));
        return Task.FromResult(new CommandOutput(result + Environment.NewLine));
    }

    private static int GetMaxNumberOfEntries(CommandCall command)
    {
        // Read the optional number parameter, which specifies how many of the most recent entries to display.
        // If not provided, defaults to -1, which indicates that all entries should be displayed.
        string? numPar = command.Arguments.FirstOrDefault(x => int.TryParse(x, out _));
        int numEntries = numPar is not null ? int.Parse(numPar) : -1;
        return numEntries;
    }
    
    private bool WriteHistoryToFile(CommandCall command)
    {
        // Read the optional -w flag, which indicates that the content of history should be append to file.
        int index = command.Arguments.IndexOf("-w");
        if (index <= -1 || (index + 1) >= command.Arguments.Count) 
            return false;
        
        string fileName = command.Arguments[index + 1];
        string[] rows = history.GetLastEntries().Select(entry => entry.Stringify()).ToArray();
        File.WriteAllLines(fileName, rows);
        return true;
    }

    private bool ReadHistoryFromFile(CommandCall command)
    {
        // Read the optional -r flag, which indicates that the content of file should be appended to history.
        int index = command.Arguments.IndexOf("-r");
        if (index <= -1 || (index + 1) >= command.Arguments.Count) 
            return false;
        
        string fileName = command.Arguments[index + 1];
        string[] rows = File.ReadAllLines(fileName);
        foreach (string row in rows)
        {
            if(string.IsNullOrWhiteSpace(row))
                continue;
                
            string[] parts = row.Split(' ');
            if (parts.Length <= 0)
                continue;
                
            var entry = new HistoryEntry(parts.First(), parts.Skip(1).ToArray());
            history.Publish(entry);
        }
        return true;
    }
}