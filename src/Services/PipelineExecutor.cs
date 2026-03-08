using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Services;

/// <summary>
///     Executes a parsed <see cref="Prompt" /> as a pipeline of commands.
///     Each command's stdout is piped as stdin to the next command.
///     Only the last command's output is written to the console (or redirected to a file).
///     Stderr from non-last commands is printed immediately.
/// </summary>
public sealed class PipelineExecutor(
    OutputWriter outputWriter,
    CommandResolver commandResolver)
{
    /// <summary>
    ///     Runs every <see cref="CommandCall" /> in <paramref name="prompt" /> in order,
    ///     threading piped output between stages.
    /// </summary>
    /// <returns>
    ///     <c>true</c> if the pipeline contained a terminating command (e.g. <c>exit</c>);
    ///     otherwise <c>false</c>.
    /// </returns>
    public async Task<bool> ExecuteAsync(Prompt prompt, CancellationToken token)
    {
        string? pipedOutput = null;

        for (int i = 0; i < prompt.Commands.Count; i++)
        {
            var command = prompt.Commands[i];
            bool isLast = i == prompt.Commands.Count - 1;

            var handler = commandResolver.Resolve(command.CommandName);
            var result = await handler.ExecuteAsync(command, pipedOutput, token).ConfigureAwait(false);

            if (result.IsTerminating)
                return true;

            if (isLast)
            {
                // Last command — write output to console / redirect to file.
                await outputWriter.WriteAsync(result, command, token).ConfigureAwait(false);
                pipedOutput = null;
            }
            else
            {
                // Non-last command — pipe stdout forward; print stderr immediately.
                if (!string.IsNullOrEmpty(result.Stderr))
                    Console.Write(result.Stderr);
                pipedOutput = result.Stdout;
            }
        }

        return false;
    }
}