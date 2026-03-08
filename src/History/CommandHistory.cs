using System.Collections.Concurrent;
using System.Collections.ObjectModel;

namespace Codecrafters.Shell.History;

/// <summary>
///     Thread-safe command history store that acts as both
///     <see cref="ICommandHistoryPublisher" /> (write-side) and
///     <see cref="ICommandHistorySubscriber" /> (read-side).
///     Internally subscribes to its own <see cref="HistoryEntryObservable" />
///     so that entries emitted via the observable are automatically persisted.
/// </summary>
public sealed class CommandHistory : ICommandHistoryPublisher, ICommandHistorySubscriber, IDisposable
{
    private readonly ConcurrentQueue<HistoryEntry> _entries = [];
    private readonly IDisposable _newEntryDisposable;
    private bool _disposed;

    /// <summary>
    ///     Initializes the history and wires up an internal observer that calls
    ///     <see cref="Publish" /> whenever a <see cref="HistoryEntry" /> is emitted
    ///     through <see cref="NewEntry" />.
    /// </summary>
    public CommandHistory()
    {
        NewEntry = new HistoryEntryObservable();
        _newEntryDisposable = NewEntry.Subscribe(new HistoryEntryObserver(this));
    }

    /// <summary>
    ///     A read-only snapshot of every entry recorded so far, in insertion order.
    /// </summary>
    public ReadOnlyCollection<HistoryEntry> Entries => _entries.ToList().AsReadOnly();

    /// <inheritdoc />
    public void Publish(HistoryEntry entry)
    {
        entry.Number = _entries.Count + 1;
        _entries.Enqueue(entry);
    }

    /// <summary>
    ///     Removes all entries from the history.
    /// </summary>
    public void Clear()
    {
        _entries.Clear();
    }

    /// <inheritdoc />
    public IObservable<HistoryEntry>? NewEntry { get; }

    /// <summary>
    ///     Internal observer that forwards each emitted <see cref="HistoryEntry" />
    ///     to <see cref="CommandHistory.Publish" /> for persistence.
    /// </summary>
    private class HistoryEntryObserver(CommandHistory history) : IObserver<HistoryEntry>
    {
        /// <inheritdoc />
        public void OnCompleted()
        {
            // No-op
        }

        /// <inheritdoc />
        public void OnError(Exception error)
        {
            // No-op
        }

        /// <inheritdoc />
        public void OnNext(HistoryEntry value)
        {
            history.Publish(value);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        
        _newEntryDisposable.Dispose();
        
        _disposed = true;
    }

    public IEnumerable<HistoryEntry> GetLastEntries(int? numEntries)
    {
        return numEntries is > 0 ? Entries.TakeLast(numEntries.Value) : Entries;
    }
}