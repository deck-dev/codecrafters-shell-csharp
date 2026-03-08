namespace Codecrafters.Shell.History;

/// <summary>
///     Write-side contract for the command history.
///     Implementations accept a <see cref="HistoryEntry" /> and persist it.
/// </summary>
public interface ICommandHistoryPublisher
{
    /// <summary>
    ///     Records a new <paramref name="entry" /> in the command history.
    /// </summary>
    /// <param name="entry">The history entry to store.</param>
    void Publish(HistoryEntry entry);
}