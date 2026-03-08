using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command;

/// <summary>
///     Unified contract for all shell commands (built-in and external).
///     Each implementation handles a specific command name and returns a
///     <see cref="CommandOutput" /> with captured stdout/stderr text.
/// </summary>
public interface IShellCommand
{
    /// <summary>
    ///     The command name this handler is responsible for (e.g. <c>"echo"</c>, <c>"cd"</c>).
    ///     Returns <c>null</c> for the catch-all external command handler.
    /// </summary>
    string? CommandName { get; }

    /// <summary>
    ///     Executes the command described by <paramref name="command" />.
    /// </summary>
    /// <param name="command">The parsed command call (name, arguments, redirection info).</param>
    /// <param name="pipedInput">
    ///     Standard input text piped from the previous command in the pipeline.
    ///     <c>null</c> when this is the first (or only) command.
    /// </param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>A <see cref="CommandOutput" /> with captured stdout and stderr.</returns>
    Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token);
}