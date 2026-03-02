// File documentation: part of the Codecrafters.Shell implementation.
using System.Diagnostics;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Parser;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Commands.External;

public sealed class ExternalCommand(CommandFetcher commandFetcher) : ICommand<ExternalRequest, string>
{
    /// <summary>
    /// Executes an external program resolved from PATH and returns the stream content that should remain visible on the shell.
    /// </summary>
    /// <param name="request">The command name, arguments and optional redirection metadata.</param>
    /// <param name="token">Cancellation token for process execution.</param>
    /// <returns>The output content that should be printed to console by the caller.</returns>
    public async Task<string> ExecuteAsync(ExternalRequest request, CancellationToken token)
    {
        string? fileName = await commandFetcher.FirstOrDefaultInPathAsync(request.CommandName, token)
            .ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(fileName))
            return await ExecuteProgramAsync(fileName, request.Arguments, request.RedirectionType, request.TextToRedirect, token);
        Console.WriteLine($"{request.CommandName}: command not found");
        return string.Empty;
    }
    
    /// <summary>
    /// Runs the external executable, captures both streams, applies redirection when requested, and returns printable content.
    /// </summary>
    private static async Task<string> ExecuteProgramAsync(
        string fileName,
        IEnumerable<string>? arguments,
        RedirectionType redirectionType,
        string? textToRedirect,
        CancellationToken token)
    {
        string executableName = Path.GetFileName(fileName);
        string? executableDirectory = Path.GetDirectoryName(fileName);
        var startInfo = new ProcessStartInfo
        {
            FileName = executableName,
            WorkingDirectory = executableDirectory ?? Directory.GetCurrentDirectory(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        foreach (string argument in arguments ?? [])
            startInfo.ArgumentList.Add(argument);
        
        using var p = Process.Start(startInfo) ?? throw new InvalidOperationException($"Failed to start process: {executableName}");
        var stdoutTask = p.StandardOutput.ReadToEndAsync(token);
        var stderrTask = p.StandardError.ReadToEndAsync(token);
        await p.WaitForExitAsync(token).ConfigureAwait(false);

        string stdout = await stdoutTask.ConfigureAwait(false);
        string stderr = await stderrTask.ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(textToRedirect))
        {
            // 2>: write stderr to file and keep stdout visible in terminal.
            if (redirectionType == RedirectionType.Error)
            {
                await File.WriteAllTextAsync(textToRedirect, stderr, token).ConfigureAwait(false);
                return stdout;
            }

            // 1>/ >: write stdout to file and keep stderr visible in terminal.
            await File.WriteAllTextAsync(textToRedirect, stdout, token).ConfigureAwait(false);
            return stderr;
        }

        return stdout;
    }
}
