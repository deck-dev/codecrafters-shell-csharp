using System.Diagnostics;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Parser;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Commands.External;

public sealed class ExternalCommand(ExternalCommandFetcher externalCommandFetcher) : ICommand<ExternalRequest, ExternalResponse>
{
    /// <summary>
    /// Executes an external program resolved from PATH and returns the stream content that should remain visible on the shell.
    /// </summary>
    /// <param name="request">The command name, arguments and optional redirection metadata.</param>
    /// <param name="token">Cancellation token for process execution.</param>
    /// <returns>The output content that should be printed to console by the caller.</returns>
    public async Task<ExternalResponse> ExecuteAsync(ExternalRequest request, CancellationToken token)
    {
        string? fileName = await externalCommandFetcher.FirstOrDefaultInPathAsync(request.CommandName, token)
            .ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            (string output, string error) = await ExecuteProgramAsync(fileName, request.Arguments, request.RedirectionChannel, token);
            return new ExternalResponse(output, error);
        }
        Console.WriteLine($"{request.CommandName}: command not found");
        return new ExternalResponse(string.Empty, string.Empty);
    }
    
    /// <summary>
    /// Runs the external executable, captures both streams, applies redirection when requested, and returns printable content.
    /// </summary>
    private static async Task<(string, string)> ExecuteProgramAsync(
        string fileName,
        IEnumerable<string>? arguments,
        RedirectionChannel redirectionChannel,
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

        return (stdout, stderr);
    }
}
