// File documentation: part of the Codecrafters.Shell implementation.
using System.Diagnostics.CodeAnalysis;

namespace Codecrafters.Shell.Services;

public sealed class ExternalCommandFetcher(FileStrategyFactory factory)
{
    private const string PathEnvVariable = "PATH";

    /// <summary>
    /// Returns the first executable matching the command name found in <c>PATH</c>.
    /// </summary>
    /// <param name="commandName">The command name to locate.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The full path when found; otherwise <see langword="null"/>.</returns>
    public async Task<string?> FirstOrDefaultInPathAsync(string commandName,
        CancellationToken cancellationToken = default)
    {
        string[] paths = Environment.GetEnvironmentVariable(PathEnvVariable)?.Split(Path.PathSeparator) ?? [];
        var strategy = factory.Create(Environment.OSVersion.Platform);

        foreach (string path in paths)
        {
            try
            {
                string filePath = Path.Combine(path, commandName);
                string? cmd = await strategy.FirstOrDefaultAsync(filePath, cancellationToken).ConfigureAwait(false);
                if (cmd is not null)
                    return cmd;
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist,
                // or we don't have permissions to access it
            }
        }

        return null;
    }

    public async Task<string?> FirstThatStartsWithInPathAsync(string partial, CancellationToken cancellationToken = default)
    {
        string[] paths = Environment.GetEnvironmentVariable(PathEnvVariable)?.Split(Path.PathSeparator) ?? [];
        var strategy = factory.Create(Environment.OSVersion.Platform);

        foreach (string path in paths)
        {
            try
            {
                string? filePath = Directory.GetFiles(path).FirstOrDefault(f => 
                    Path.GetFileName(f).StartsWith(partial, StringComparison.OrdinalIgnoreCase));
                if (string.IsNullOrWhiteSpace(filePath))
                    continue;
                
                string? cmd = await strategy.FirstOrDefaultAsync(filePath, cancellationToken).ConfigureAwait(false);
                if (cmd is not null)
                    return Path.GetFileName(cmd);
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist,
                // or we don't have permissions to access it
            }
        }

        return null;
    }
}