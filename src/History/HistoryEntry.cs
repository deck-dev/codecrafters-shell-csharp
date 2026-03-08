namespace Codecrafters.Shell.History;

/// <summary>
///     Immutable record representing a single entry in the command history.
/// </summary>
/// <param name="CommandName">The raw command text that was executed.</param>
public sealed record HistoryEntry(string CommandName, IEnumerable<string>? Arguments)
{
    public int Number { get; set; }
}