// File documentation: part of the Codecrafters.Shell implementation.
using System.Text;

namespace Codecrafters.Shell.Services;

/// <summary>
/// Reads user input from the console character-by-character, providing
/// real-time Tab autocompletion for both builtin and external commands.
/// </summary>
public sealed class PromptInputReader(
    BuiltInCommandFetcher builtinCmdFetcher,
    ExternalCommandFetcher externalCmdFetcher)
{
    /// <summary>
    /// Duration to wait after the first Tab press before treating it as a single-tab action.
    /// If a second Tab arrives within this window it is treated as a double-tab.
    /// </summary>
    private static readonly TimeSpan TabTimeout = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Cancellation source used to signal <see cref="HandleTabAsync"/> that a new key
    /// has arrived in the main read loop, aborting the tab-timeout wait.
    /// <c>null</c> when no tab timeout is in progress.
    /// </summary>
    private CancellationTokenSource? _tabCts;

    /// <summary>
    /// The partial input captured at the moment the first Tab was pressed.
    /// Used by the main loop to decide between single-tab and double-tab after cancellation.
    /// </summary>
    private string _tabPartial = string.Empty;
    
    /// <summary>
    /// Reads user input character-by-character using <see cref="Console.ReadKey(bool)"/>,
    /// intercepting special keys before they reach the input buffer.
    /// <para>
    /// All <c>ReadKey</c> calls happen exclusively in this loop. Tab single/double
    /// detection works by cooperation with <see cref="HandleTabAsync"/>: when Tab is
    /// pressed, <c>HandleTabAsync</c> starts a timeout delay. The next key read here
    /// cancels that delay via <see cref="_tabCts"/>, and this loop then decides whether
    /// to run the single-tab or double-tab path based on the key that was pressed.
    /// </para>
    /// </summary>
    /// <returns>The complete user input line, trimmed of leading whitespace.</returns>
    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        var input = new StringBuilder();
        bool awaitingSecondTab = false;

        while (true)
        {
            try
            {
                var keyInfo = Console.ReadKey(intercept: true);

                // Handle second tab
                if (awaitingSecondTab)
                {
                    awaitingSecondTab = false;
                    if (await HandleAwaitingSecondTabAsync(input, keyInfo, cancellationToken).ConfigureAwait(false))
                        continue;
                }
                
                // Char read loop
                switch (keyInfo.Key)
                {
                    case ConsoleKey.Enter:
                        Console.WriteLine();
                        return input.ToString().TrimStart();

                    case ConsoleKey.Backspace:
                        HandleBackspace(input);
                        break;

                    case ConsoleKey.Tab:
                        _tabPartial = input.ToString();
                        awaitingSecondTab = true;
                        // Fire-and-forget: if the timeout elapses without being cancelled,
                        // HandleTabAsync executes single-tab and clears the flag.
                        _ = HandleTabAsync(input, cancellationToken).ContinueWith(_ =>
                        {
                            awaitingSecondTab = false;
                        }, TaskScheduler.Default);
                        break;

                    default:
                        HandleCharacter(input, keyInfo);
                        break;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }

    /// <summary>
    /// Cancels the in-flight tab timeout and disposes the <see cref="_tabCts"/>.
    /// </summary>
    private async Task CancelTabTimeoutAsync()
    {
        if (_tabCts is not null)
        {
            await _tabCts.CancelAsync().ConfigureAwait(false);
            _tabCts.Dispose();
            _tabCts = null;
        }
    }

    /// <summary>
    /// Handles a key press that arrived while awaiting a potential second Tab.
    /// Cancels the tab-timeout delay, then decides:
    /// <list type="bullet">
    ///   <item>If the key is another Tab → executes double-tab behavior and returns <c>true</c>
    ///         (signaling the caller to <c>continue</c> the loop).</item>
    ///   <item>Otherwise → executes single-tab behavior and returns <c>false</c>
    ///         so the caller falls through to normal key handling.</item>
    /// </list>
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="keyInfo">The key that was just pressed.</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    /// <returns>
    /// <c>true</c> if the key was fully consumed (double-tab); <c>false</c> if the
    /// caller should still process the key normally after single-tab completion.
    /// </returns>
    private async Task<bool> HandleAwaitingSecondTabAsync(
        StringBuilder input, ConsoleKeyInfo keyInfo, CancellationToken cancellationToken)
    {
        // Cancel the timeout so HandleTabAsync returns without triggering single-tab.
        await CancelTabTimeoutAsync().ConfigureAwait(false);

        if (keyInfo.Key == ConsoleKey.Tab)
        {
            // Second Tab within the window → double-tab.
            await HandleDoubleTabAsync(input, _tabPartial, cancellationToken).ConfigureAwait(false);
            return true;
        }

        // Non-Tab key within the window → single-tab, then let the caller process the key.
        await HandleSingleTabAsync(input, _tabPartial, cancellationToken).ConfigureAwait(false);
        return false;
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
    /// Waits for the tab timeout to elapse. If the timeout completes without being
    /// canceled (i.e. no key arrived in the main loop), executes single-tab behavior.
    /// If canceled by a new key press, returns immediately — the main loop handles
    /// the decision.
    /// <para>
    /// This method never calls <see cref="Console.ReadKey(bool)"/>; all key reading
    /// is done exclusively by the main <see cref="ReadAsync"/> loop.
    /// </para>
    /// </summary>
    /// <param name="input">The current input buffer.</param>
    /// <param name="cancellationToken">External cancellation token.</param>
    private async Task HandleTabAsync(StringBuilder input, CancellationToken cancellationToken)
    {
        _tabCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        string partial = _tabPartial;

        try
        {
            await Task.Delay(TabTimeout, _tabCts.Token).ConfigureAwait(false);

            // Timeout elapsed without cancellation → single-tab.
            await HandleSingleTabAsync(input, partial, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Canceled by the main loop — it will handle single/double tab decision.
        }
        finally
        {
            if (_tabCts is not null)
            {
                _tabCts.Dispose();
                _tabCts = null;
            }
        }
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
        else
        {
            RingBell();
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
}
