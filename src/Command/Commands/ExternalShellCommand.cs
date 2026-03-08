using System.Diagnostics;
using Codecrafters.Shell.Parser;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Command.Commands;

/// <summary>
///     Catch-all shell command handler for external programs found in PATH.
///     <see cref="CommandResolver" /> uses this as a fallback when no built-in matches.
/// </summary>
public sealed class ExternalShellCommand(ExternalCommandFetcher externalCommandFetcher) : IShellCommand
{
    /// <inheritdoc />
    public string? CommandName => null;

    /// <inheritdoc />
    public async Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        string? fileName = await externalCommandFetcher
            .FirstThatMatchAsync(command.CommandName, token)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(fileName))
            return new CommandOutput(Stderr: $"{command.CommandName}: command not found\n");

        return await RunProcessAsync(fileName, command.Arguments, pipedInput, token)
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Spawns the external executable, optionally pipes <paramref name="stdinInput" />
    ///     into its standard input, and captures both stdout and stderr.
    /// </summary>
    private static async Task<CommandOutput> RunProcessAsync(
        string fileName,
        IEnumerable<string> arguments,
        string? stdinInput,
        CancellationToken token)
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

        using var p = Process.Start(startInfo)
                      ?? throw new InvalidOperationException($"Failed to start process: {executableName}");

        if (!string.IsNullOrEmpty(stdinInput))
            await p.StandardInput.WriteAsync(stdinInput.AsMemory(), token).ConfigureAwait(false);
        p.StandardInput.Close();

        var stdoutTask = p.StandardOutput.ReadToEndAsync(token);
        var stderrTask = p.StandardError.ReadToEndAsync(token);
        await p.WaitForExitAsync(token).ConfigureAwait(false);

        string stdout = await stdoutTask.ConfigureAwait(false);
        string stderr = await stderrTask.ConfigureAwait(false);

        return new CommandOutput(stdout, stderr);
    }
}