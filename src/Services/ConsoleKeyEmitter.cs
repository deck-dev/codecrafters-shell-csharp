using System.Diagnostics;

namespace Codecrafters.Shell.Services;

/// <summary>
/// Emits <see cref="SingleKeyPressed"/> or <see cref="DoubleKeyPressed"/> notifications
/// by feeding raw key presses into <see cref="OnKeyPress"/>.
/// <para>
/// Only keys included in the <c>trackedKeys</c> set participate in double-press
/// detection (two identical presses within a 200 ms window).
/// All other keys are emitted through <see cref="SingleKeyPressed"/> immediately.
/// </para>
/// <para>
/// Implements <see cref="IObservable{T}"/> from scratch — no Rx dependency required.
/// </para>
/// </summary>
public sealed class ConsoleKeyEmitter : IDisposable
{
    /// <summary>
    /// Maximum elapsed time between two identical key presses for them to be
    /// considered a "double press".
    /// </summary>
    private static readonly TimeSpan DoublePressWindow = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// The set of keys that participate in double-press detection.
    /// Keys not in this set are always emitted via <see cref="SingleKeyPressed"/>.
    /// </summary>
    private readonly HashSet<ConsoleKey> _trackedKeys;

    /// <summary>The tracked key currently waiting for a potential second press.</summary>
    private ConsoleKeyInfo? _pending;

    /// <summary>Timestamp of the pending key press.</summary>
    private readonly Stopwatch _stopwatch = new();

    /// <summary>Timer that fires when the double-press window expires.</summary>
    private CancellationTokenSource? _windowCts;

    /// <summary>Backing subject for <see cref="SingleKeyPressed"/>.</summary>
    private readonly KeySubject _singleSubject = new();

    /// <summary>Backing subject for <see cref="DoubleKeyPressed"/>.</summary>
    private readonly KeySubject _doubleSubject = new();

    /// <summary>
    /// Raised when a key is pressed once (no identical tracked key followed within
    /// <see cref="DoublePressWindow"/>).
    /// </summary>
    public IObservable<ConsoleKeyInfo> SingleKeyPressed => _singleSubject;

    /// <summary>
    /// Raised when a tracked key is pressed twice within <see cref="DoublePressWindow"/>.
    /// The emitted value is the key that was double-pressed.
    /// </summary>
    public IObservable<ConsoleKeyInfo> DoubleKeyPressed => _doubleSubject;

    /// <summary>
    /// Creates a new emitter that tracks the specified keys for double-press detection.
    /// </summary>
    /// <param name="trackedKeys">
    /// Keys that should participate in double-press detection. All other keys are
    /// emitted through <see cref="SingleKeyPressed"/> immediately.
    /// </param>
    public ConsoleKeyEmitter(params ConsoleKey[] trackedKeys)
    {
        _trackedKeys = new HashSet<ConsoleKey>(trackedKeys);
    }

    /// <summary>
    /// Pushes a key press into the emitter pipeline. Depending on the key and timing,
    /// either <see cref="SingleKeyPressed"/> or <see cref="DoubleKeyPressed"/> will
    /// be notified synchronously before this method returns (or asynchronously when
    /// the timeout fires for a pending tracked key).
    /// </summary>
    /// <param name="keyInfo">The key that was pressed.</param>
    public void OnKeyPress(ConsoleKeyInfo keyInfo)
    {
        // If a tracked key is pending, resolve it first.
        if (_pending.HasValue)
        {
            CancelWindow();

            if (keyInfo.Key == _pending.Value.Key && _stopwatch.Elapsed <= DoublePressWindow)
            {
                // Same tracked key within the window → double press.
                var key = _pending.Value;
                _pending = null;
                _stopwatch.Reset();
                _doubleSubject.Emit(key);
                return;
            }

            // Different key or window expired → flush pending as single.
            var flushed = _pending.Value;
            _pending = null;
            _stopwatch.Reset();
            _singleSubject.Emit(flushed);
        }

        // Non-tracked keys are emitted as single immediately.
        if (!_trackedKeys.Contains(keyInfo.Key))
        {
            _singleSubject.Emit(keyInfo);
            return;
        }

        // Tracked key — store as pending and start the timeout window.
        _pending = keyInfo;
        _stopwatch.Restart();
        StartWindow();
    }

    /// <summary>
    /// Starts an async timer. When it fires (if not canceled), the pending key
    /// is flushed as a single press.
    /// </summary>
    private void StartWindow()
    {
        _windowCts = new CancellationTokenSource();
        var cts = _windowCts;
        var capturedKey = _pending!.Value;

        _ = Task.Delay(DoublePressWindow, cts.Token).ContinueWith(_ =>
        {
            if (cts.IsCancellationRequested) return;

            // Timeout expired — flush as single press.
            if (!_pending.HasValue || _pending.Value.Key != capturedKey.Key)
                return;
            _pending = null;
            _stopwatch.Reset();
            _singleSubject.Emit(capturedKey);
        }, TaskScheduler.Default);
    }

    /// <summary>
    /// Cancels the in-flight timeout window.
    /// </summary>
    private void CancelWindow()
    {
        if (_windowCts is null) return;
        _windowCts.Cancel();
        _windowCts.Dispose();
        _windowCts = null;
    }

    /// <summary>
    /// Completes both subjects and releases resources.
    /// </summary>
    public void Dispose()
    {
        CancelWindow();
        _singleSubject.Complete();
        _doubleSubject.Complete();
    }

    /// <summary>
    /// Minimal <see cref="IObservable{T}"/> implementation backed by a list of observers.
    /// Supports multiple concurrent subscribers and is thread-safe.
    /// </summary>
    private sealed class KeySubject : IObservable<ConsoleKeyInfo>
    {
        private readonly List<IObserver<ConsoleKeyInfo>> _observers = [];
        private readonly object _lock = new();

        /// <summary>
        /// Subscribes an observer. Returns an <see cref="IDisposable"/> that removes
        /// the subscription when disposed.
        /// </summary>
        public IDisposable Subscribe(IObserver<ConsoleKeyInfo> observer)
        {
            lock (_lock) _observers.Add(observer);
            return new Unsubscriber(this, observer);
        }

        /// <summary>
        /// Pushes a value to all current observers.
        /// </summary>
        public void Emit(ConsoleKeyInfo value)
        {
            IObserver<ConsoleKeyInfo>[] snapshot;
            lock (_lock) snapshot = _observers.ToArray();
            foreach (var observer in snapshot) observer.OnNext(value);
        }

        /// <summary>
        /// Signals completion to all current observers and clears the list.
        /// </summary>
        public void Complete()
        {
            IObserver<ConsoleKeyInfo>[] snapshot;
            lock (_lock)
            {
                snapshot = _observers.ToArray();
                _observers.Clear();
            }
            foreach (var observer in snapshot) observer.OnCompleted();
        }

        /// <summary>
        /// Removes a single observer from the subscription list on dispose.
        /// </summary>
        private sealed class Unsubscriber(KeySubject subject, IObserver<ConsoleKeyInfo> observer) : IDisposable
        {
            public void Dispose()
            {
                lock (subject._lock) subject._observers.Remove(observer);
            }
        }
    }
}
