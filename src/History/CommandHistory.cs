using System.Collections.Concurrent;
using Codecrafters.Shell.Extensions;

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
    private int _currentIndex;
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

    public void LoadHistory()
    {
        string? filename = EnvironmentUtils.FirstOrDefault("HISTFILE");
        if (string.IsNullOrWhiteSpace(filename))
            return;

        try
        {
            string[] lines = File.ReadAllLines(filename);
            foreach (string line in lines)
            {
                string[] parts = line.Split(' ');
                if (parts.Length <= 0)
                    continue;
                var entry = new HistoryEntry(parts.First(), parts.Skip(1));
                Publish(entry);
            }
        }
        catch (Exception e)
        {
            Console.WriteLine("Cannot read HISTFILE: " + e.Message);
        }
    }

    public void SaveHistory()
    {
        string? filename = EnvironmentUtils.FirstOrDefault("HISTFILE");
        if (string.IsNullOrWhiteSpace(filename))
            return;

        try
        {
            File.WriteAllLines(filename, _entries.Select(e => e.Stringify()));
        }
        catch (Exception e)
        {
            Console.WriteLine("Cannot write HISTFILE: " + e.Message);
        }
    }
    
    /// <inheritdoc />
    public void Publish(HistoryEntry entry)
    {
        _currentIndex = _entries.Count + 1;
        entry.Number = _currentIndex;
        _entries.Enqueue(entry);
    }

    public HistoryEntry? Next()
    {
        _currentIndex = Math.Clamp(++_currentIndex, 0, _entries.Count - 1);
        
        return _entries.IsEmpty
            ? null
            : _entries.ElementAt(_currentIndex);
    }
    
    public HistoryEntry? Previous()
    {
        _currentIndex = Math.Clamp(--_currentIndex, 0, _entries.Count - 1);
        
        return _entries.IsEmpty
            ? null
            : _entries.ElementAt(_currentIndex);
    }

    /// <inheritdoc />
    public IObservable<HistoryEntry>? NewEntry { get; }

    /// <summary>
    /// Length of the history, i.e. the total number of entries that have been published.
    /// </summary>
    public int Length => _entries.Count;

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

    public IEnumerable<HistoryEntry> GetLastEntries(int? numEntries = null)
    {
        return numEntries is > 0 ? _entries.TakeLast(numEntries.Value) : _entries;
    }
}