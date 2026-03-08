namespace Codecrafters.Shell.History;

/// <summary>
///     Custom <see cref="IObservable{T}" /> implementation for
///     <see cref="HistoryEntry" /> notifications. Maintains a list of
///     subscribers and fans out each entry via <see cref="Notify" />.
/// </summary>
public sealed class HistoryEntryObservable : IObservable<HistoryEntry>
{
    private readonly List<IObserver<HistoryEntry>> _observers = [];

    /// <summary>
    ///     Registers an observer to receive future <see cref="HistoryEntry" /> notifications.
    /// </summary>
    /// <param name="observer">The observer to subscribe.</param>
    /// <returns>
    ///     An <see cref="IDisposable" /> that, when disposed, removes the
    ///     <paramref name="observer" /> from the subscriber list.
    /// </returns>
    public IDisposable Subscribe(IObserver<HistoryEntry> observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
        return new Unsubscriber(_observers, observer);
    }

    /// <summary>
    ///     Pushes a <paramref name="entry" /> to every subscribed observer
    ///     via <see cref="IObserver{T}.OnNext" />.
    /// </summary>
    /// <param name="entry">The history entry to broadcast.</param>
    public void Notify(HistoryEntry entry)
    {
        foreach (var observer in _observers)
            observer.OnNext(entry);
    }

    /// <summary>
    ///     Removes a single observer from the subscriber list when disposed,
    ///     effectively unsubscribing it from future notifications.
    /// </summary>
    private class Unsubscriber(List<IObserver<HistoryEntry>> observers, IObserver<HistoryEntry> observer)
        : IDisposable
    {
        /// <summary>
        ///     Unsubscribes the observer by removing it from the shared list.
        /// </summary>
        public void Dispose()
        {
            observers.Remove(observer);
        }
    }
}