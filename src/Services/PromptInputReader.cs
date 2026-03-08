// File documentation: part of the Codecrafters.Shell implementation.
using System.Text;

namespace Codecrafters.Shell.Services;

/// <summary>
/// Reads user input from the console character-by-character, providing
/// real-time Tab autocompletion for both builtin and external commands.
/// <para>
/// Key presses are fed into <see cref="ConsoleKeyEmitter"/> which exposes
/// <see cref="ConsoleKeyEmitter.SingleKeyPressed"/> and
/// <see cref="ConsoleKeyEmitter.DoubleKeyPressed"/> as <see cref="IObservable{T}"/>.
/// This class subscribes to those observables to handle input and tab completion.
/// Non-tracked keys are emitted immediately; only Tab participates in the
/// double-press time window.
/// </para>
/// </summary>
public sealed class PromptInputReader(
    BuiltInCommandFetcher builtinCmdFetcher,
    ExternalCommandFetcher externalCmdFetcher)
{
    private readonly ConsoleKeyEmitter _keyEmitter = new(ConsoleKey.Tab);

    /// <summary>
    /// Reads user input character-by-character using <see cref="Console.ReadKey(bool)"/>,
    /// intercepting special keys before they reach the input buffer.
    /// <para>
    /// All <c>ReadKey</c> calls happen exclusively in this loop. Each key is pushed
    /// into <see cref="ConsoleKeyEmitter.OnKeyPress"/>. The emitter notifies
    /// subscribers of <see cref="ConsoleKeyEmitter.SingleKeyPressed"/> or
    /// <see cref="ConsoleKeyEmitter.DoubleKeyPressed"/> based on timing.
    /// A <see cref="TaskCompletionSource{TResult}"/> is used to bridge the
    /// observable callbacks back to the async loop.
    /// </para>
    /// </summary>
    /// <returns>The complete user input line, trimmed of leading whitespace.</returns>
    public Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        var input = new StringBuilder();
        var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Register cancellation so the task completes if the token fires.
        cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));

        var singleSub = _keyEmitter.SingleKeyPressed.Subscribe(
            new KeyObserver(keyInfo => HandleSingleKey(input, keyInfo, tcs)));

        var doubleSub = _keyEmitter.DoubleKeyPressed.Subscribe(
            new KeyObserver(keyInfo => HandleDoubleKey(input, keyInfo)));

        // When the task completes (Enter pressed or cancelled), unsubscribe.
        tcs.Task.ContinueWith(_ =>
        {
            singleSub.Dispose();
            doubleSub.Dispose();
        }, TaskScheduler.Default);

        // Blocking read loop on a background thread — feeds keys into the emitter.
        _ = Task.Run(() =>
        {
            while (!tcs.Task.IsCompleted)
            {
                var keyInfo = Console.ReadKey(intercept: true);
                if (tcs.Task.IsCompleted) break;
                _keyEmitter.OnKeyPress(keyInfo);
            }
        }, cancellationToken);

        return tcs.Task;
    }

    /// <summary>
    /// Handles a single key press (emitted by <see cref="ConsoleKeyEmitter.SingleKeyPressed"/>).
    /// For Enter, completes the <paramref name="tcs"/> with the final input.
    /// For Tab, triggers single-tab autocomplete.
    /// For Backspace, removes the last character.
    /// For all others, appends the character.
    /// </summary>
    private void HandleSingleKey(StringBuilder input, ConsoleKeyInfo keyInfo, TaskCompletionSource<string> tcs)
    {
        switch (keyInfo.Key)
        {
            case ConsoleKey.Enter:
                Console.WriteLine();
                tcs.TrySetResult(input.ToString().TrimStart());
                break;

            case ConsoleKey.Backspace:
                HandleBackspace(input);
                break;

            case ConsoleKey.Tab:
                // Fire-and-forget — single-tab completion is async but we're in
                // a synchronous observer callback; exceptions are swallowed.
                _ = HandleSingleTabAsync(input, input.ToString(), CancellationToken.None);
                break;

            default:
                HandleCharacter(input, keyInfo);
                break;
        }
    }

    /// <summary>
    /// Handles a double key press (emitted by <see cref="ConsoleKeyEmitter.DoubleKeyPressed"/>).
    /// Only Tab has special double-press behavior.
    /// </summary>
    private void HandleDoubleKey(StringBuilder input, ConsoleKeyInfo keyInfo)
    {
        if (keyInfo.Key == ConsoleKey.Tab)
            _ = HandleDoubleTabAsync(input, input.ToString(), CancellationToken.None);
    }

    /// <summary>
    /// Removes the last character from the input buffer and the console.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    private static void HandleBackspace(StringBuilder input)
    {
        if (input.Length <= 0) 
            return;
        input.Remove(input.Length - 1, 1);
        Console.Write("\b \b");
    }

    /// <summary>
    /// Single-tab behavior: autocomplete with the first matching command.
    /// Searches builtins first, then external commands in <c>PATH</c>.
    /// If a match is found the prompt is replaced with the full command name
    /// followed by a space. Otherwise, a bell character is emitted.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="partial">The text typed so far (prefix to match).</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private async Task HandleSingleTabAsync(StringBuilder input, string partial, CancellationToken cancellationToken)
    {
        string? cmd = await builtinCmdFetcher.FirstThatStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(cmd))
            cmd = await externalCmdFetcher.FirstThatStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(cmd))
            RingBell();
        else
            WriteCompleteCommand(input, cmd);
    }

    /// <summary>
    /// Double-tab behavior: display all matching commands.
    /// Collects matches from both builtins and external commands, sorts them,
    /// prints them separated by two spaces, then re-displays the prompt with
    /// the original prefix so the user can continue typing.
    /// If no matches exist a bell character is emitted.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="partial">The text typed so far (prefix to match).</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private async Task HandleDoubleTabAsync(StringBuilder input, string partial, CancellationToken cancellationToken)
    {
        RingBell();
        
        var builtInMatches = await builtinCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);
        var externalMatches = await externalCmdFetcher.WhereStartsWithAsync(partial, cancellationToken).ConfigureAwait(false);

        string[] allMatches = builtInMatches.ToArray().Concat(externalMatches).Order().ToArray();
        if (allMatches.Length != 0)
        {
            // Show all commands that match the current input, separated by two spaces.
            Console.WriteLine();
            DisplayCommands(allMatches);

            // Display a new prompt with the original command prefix.
            Console.WriteLine();
            Console.Write("$ ");
            input.Clear();
            input.Append(partial);
            Console.Write(input.ToString());
        }
    }

    /// <summary>
    /// Emits a bell character to signal that no autocompletion match was found.
    /// </summary>
    private static void RingBell() => Console.Write('\x07');

    /// <summary>
    /// Clears the current console input and replaces it with the completed command
    /// followed by a trailing space.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cmd">The fully matched command name.</param>
    private static void WriteCompleteCommand(StringBuilder input, string cmd)
    {
        // Erase the current input by writing backspaces over each character,
        // then overwrite with spaces and backspace again to clear the line.
        int length = input.Length;
        Console.Write(new string('\b', length));
        Console.Write(new string(' ', length));
        Console.Write(new string('\b', length));

        input.Clear();
        input.Append(cmd);
        input.Append(' ');
        Console.Write(input.ToString());
    }

    /// <summary>
    /// Appends a printable character to the input buffer and echoes it to the console.
    /// Non-printable characters (null char) are ignored.
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="keyInfo">The key press information.</param>
    private static void HandleCharacter(StringBuilder input, ConsoleKeyInfo keyInfo)
    {
        if (keyInfo.KeyChar == '\0') 
            return;
        input.Append(keyInfo.KeyChar);
        Console.Write(keyInfo.KeyChar);
    }
    
    /// <summary>
    /// Replaces the current console input with the completed command followed by a space.
    /// </summary>
    /// <param name="commands">The list of fully completed command names.</param>
    private static void DisplayCommands(params string[] commands)
    {
        var sb = new StringBuilder();
        foreach (string command in commands)
        {
            sb.Append(command);
            sb.Append("  ");
        }
        Console.Write(sb.ToString().Trim());
    }

    /// <summary>
    /// Bridges an <see cref="Action{T}"/> callback to <see cref="IObserver{T}"/>.
    /// </summary>
    private sealed class KeyObserver(Action<ConsoleKeyInfo> onNext) : IObserver<ConsoleKeyInfo>
    {
        public void OnNext(ConsoleKeyInfo value) => onNext(value);
        public void OnError(Exception error) { }
        public void OnCompleted() { }
    }
}
