using System.Diagnostics;
using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Commands.External;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Services;

/// <summary>
///     Executes a parsed <see cref="Prompt" /> as a pipeline of commands.
///     <para>
///         <b>Single command:</b> delegates to the resolved <see cref="IShellCommand" />
///         and writes output via <see cref="OutputWriter" />.
///     </para>
///     <para>
///         <b>Multi-command pipeline:</b> starts all external processes concurrently,
///         wiring each process's stdout stream directly into the next process's stdin
///         stream. This allows long-running producers (e.g. <c>tail -f</c>) to stream
///         data into consumers (e.g. <c>head -n 5</c>) without buffering.
///         Built-in commands in a pipeline are still handled via string capture.
///     </para>
/// </summary>
public sealed class PipelineExecutor(
    OutputWriter outputWriter,
    CommandResolver commandResolver,
    ExternalCommandFetcher externalCommandFetcher)
{
    /// <summary>
    ///     Runs every <see cref="CommandCall" /> in <paramref name="prompt" /> in order.
    /// </summary>
    /// <returns>
    ///     <c>true</c> if the pipeline contained a terminating command (e.g. <c>exit</c>);
    ///     otherwise <c>false</c>.
    /// </returns>
    public async Task<bool> ExecuteAsync(Prompt prompt, CancellationToken token)
    {
        // Single command — use the simple path.
        if (prompt.Commands.Count == 1)
            return await ExecuteSingleAsync(prompt.Commands[0], null, token).ConfigureAwait(false);

        // Multi-command pipeline — launch all external processes concurrently
        // and wire their streams together.
        return await ExecutePipelineAsync(prompt, token).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes a single command (no piping), optionally with piped string input.
    /// </summary>
    private async Task<bool> ExecuteSingleAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        var handler = commandResolver.Resolve(command.CommandName);
        var result = await handler.ExecuteAsync(command, pipedInput, token).ConfigureAwait(false);

        if (result.IsTerminating)
            return true;

        await outputWriter.WriteAsync(result, command, token).ConfigureAwait(false);
        return false;
    }

    /// <summary>
    ///     Executes a multi-command pipeline by starting all external processes
    ///     concurrently and connecting their stdout→stdin via stream copying.
    ///     Built-in commands are handled by capturing their string output.
    /// </summary>
    private async Task<bool> ExecutePipelineAsync(Prompt prompt, CancellationToken token)
    {
        var processes = new List<Process>();
        var copyTasks = new List<Task>();

        try
        {
            Process? previousProcess = null;
            string? builtinOutput = null;

            for (int i = 0; i < prompt.Commands.Count; i++)
            {
                var command = prompt.Commands[i];
                bool isLast = i == prompt.Commands.Count - 1;
                var handler = commandResolver.Resolve(command.CommandName);

                // Built-in command — run it now, capture output as string.
                if (handler is not ExternalShellCommand)
                {
                    string? input = previousProcess is not null
                        ? await previousProcess.StandardOutput.ReadToEndAsync(token).ConfigureAwait(false)
                        : builtinOutput;

                    var result = await handler.ExecuteAsync(command, input, token).ConfigureAwait(false);

                    if (result.IsTerminating)
                        return true;

                    if (isLast)
                    {
                        await outputWriter.WriteAsync(result, command, token).ConfigureAwait(false);
                        return false;
                    }

                    builtinOutput = result.Stdout;
                    previousProcess = null;
                    continue;
                }

                // External command — start the process without waiting.
                string? fileName = await externalCommandFetcher
                    .FirstThatMatchAsync(command.CommandName, token)
                    .ConfigureAwait(false);

                if (string.IsNullOrWhiteSpace(fileName))
                {
                    Console.Write($"{command.CommandName}: command not found\n");
                    return false;
                }

                var process = StartProcess(fileName, command.Arguments);
                processes.Add(process);

                // Wire input: either from the previous process's stdout, or from builtin output.
                if (previousProcess is not null)
                {
                    // Connect previous process stdout → this process stdin via stream copy.
                    // When the downstream process exits (e.g. head -n 5), the write end
                    // throws IOException (broken pipe) — that is expected and swallowed.
                    var prev = previousProcess;
                    var cur = process;
                    copyTasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            await prev.StandardOutput.BaseStream
                                .CopyToAsync(cur.StandardInput.BaseStream, token)
                                .ConfigureAwait(false);
                        }
                        catch (IOException)
                        {
                            /* broken pipe — downstream exited */
                        }
                        catch (ObjectDisposedException)
                        {
                            /* process already disposed */
                        }
                        finally
                        {
                            try
                            {
                                cur.StandardInput.Close();
                            }
                            catch
                            {
                                /* ignore */
                            }
                        }
                    }, token));
                }
                else if (builtinOutput is not null)
                {
                    // Write builtin string output to this process's stdin.
                    await process.StandardInput.WriteAsync(builtinOutput.AsMemory(), token).ConfigureAwait(false);
                    process.StandardInput.Close();
                    builtinOutput = null;
                }
                else
                {
                    // First command in pipeline with no prior input — close stdin
                    // so the process knows there is no interactive input.
                    process.StandardInput.Close();
                }

                previousProcess = process;
            }

            // The last command must be an external process at this point.
            if (previousProcess is null)
                return false;
            var lastCommand = prompt.Commands[^1];

            if (lastCommand.ShouldBeRedirected)
            {
                // With redirection, we must capture the full text.
                var stdoutTask = previousProcess.StandardOutput.ReadToEndAsync(token);
                var stderrTask = previousProcess.StandardError.ReadToEndAsync(token);

                await previousProcess.WaitForExitAsync(token).ConfigureAwait(false);

                string stdout = await stdoutTask.ConfigureAwait(false);
                string stderr = await stderrTask.ConfigureAwait(false);

                try
                {
                    await Task.WhenAll(copyTasks).ConfigureAwait(false);
                }
                catch
                {
                    /* broken pipe / disposed — expected */
                }

                var output = new CommandOutput(stdout, stderr);
                await outputWriter.WriteAsync(output, lastCommand, token).ConfigureAwait(false);
            }
            else
            {
                // Stream stdout and stderr directly to the console so that
                // output is visible immediately, even if the process hasn't
                // exited yet (e.g. head still waiting for more input from tail -f).
                var stdoutCopy = previousProcess.StandardOutput.BaseStream
                    .CopyToAsync(Console.OpenStandardOutput(), token);
                var stderrCopy = previousProcess.StandardError.BaseStream
                    .CopyToAsync(Console.OpenStandardError(), token);

                await previousProcess.WaitForExitAsync(token).ConfigureAwait(false);

                try
                {
                    await stdoutCopy.ConfigureAwait(false);
                }
                catch
                {
                    /* ignore */
                }

                try
                {
                    await stderrCopy.ConfigureAwait(false);
                }
                catch
                {
                    /* ignore */
                }

                try
                {
                    await Task.WhenAll(copyTasks).ConfigureAwait(false);
                }
                catch
                {
                    /* broken pipe / disposed — expected */
                }
            }

            return false;
        }
        finally
        {
            // Clean up all processes.
            foreach (var p in processes)
            {
                try
                {
                    if (!p.HasExited)
                        p.Kill();
                }
                catch
                {
                    /* ignore */
                }

                p.Dispose();
            }
        }
    }

    /// <summary>
    ///     Starts an external process with redirected stdin, stdout, and stderr,
    ///     without waiting for it to exit.
    /// </summary>
    private static Process StartProcess(string fileName, IEnumerable<string> arguments)
    {
        string executableName = Path.GetFileName(fileName);
        string? executableDirectory = Path.GetDirectoryName(fileName);

        var startInfo = new ProcessStartInfo
        {
            FileName = executableName,
            WorkingDirectory = executableDirectory ?? Directory.GetCurrentDirectory(),
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        return Process.Start(startInfo)
               ?? throw new InvalidOperationException($"Failed to start process: {executableName}");
    }
}