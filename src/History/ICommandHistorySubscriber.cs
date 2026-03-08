namespace Codecrafters.Shell.History;

/// <summary>
///     Read-side contract for the command history.
///     Exposes an <see cref="IObservable{T}" /> stream that notifies
///     subscribers whenever a new <see cref="HistoryEntry" /> is recorded.
/// </summary>
public interface ICommandHistorySubscriber
{
    /// <summary>
    ///     An observable stream that emits each new <see cref="HistoryEntry" />
    ///     as it is published to the history. May be <c>null</c> if observation
    ///     is not supported.
    /// </summary>
    IObservable<HistoryEntry>? NewEntry { get; }
}