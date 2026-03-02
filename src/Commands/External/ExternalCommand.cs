using System.Diagnostics;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Parser;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Commands.External;

public sealed class ExternalCommand(CommandFetcher commandFetcher) : ICommand<ExternalRequest, string>
{
    public async Task<string> ExecuteAsync(ExternalRequest request, CancellationToken token)
    {
        string? fileName = await commandFetcher.FirstOrDefaultInPathAsync(request.CommandName, token)
            .ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(fileName))
            return await ExecuteProgramAsync(fileName, request.Arguments, request.RedirectionType, token);
        Console.WriteLine($"{request.CommandName}: command not found");
        return string.Empty;
    }
    
    private static async Task<string> ExecuteProgramAsync(string fileName, IEnumerable<string>? arguments, RedirectionType redirectionType, CancellationToken token)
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
        await p.WaitForExitAsync(token).ConfigureAwait(false);
        
        if(redirectionType == RedirectionType.Error)
            return await p.StandardError.ReadToEndAsync(token).ConfigureAwait(false);
        
        return await p.StandardOutput.ReadToEndAsync(token).ConfigureAwait(false);
    }
}
