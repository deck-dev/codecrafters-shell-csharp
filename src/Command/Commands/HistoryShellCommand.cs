﻿using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

public sealed class HistoryShellCommand(CommandHistory history) : IShellCommand
{
    public string CommandName => "history";
    
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        var historyEntries = history.Entries;
        string output = string.Join("\n", historyEntries.Select(e => e.CommandName)) + "\n";
        return Task.FromResult(new CommandOutput(output));
    }
}