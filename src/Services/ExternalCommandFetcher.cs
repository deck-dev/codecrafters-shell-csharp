// File documentation: part of the Codecrafters.Shell implementation.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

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
    public async Task<string?> FirstThatMatchAsync(string commandName,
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

    /// <summary>
    /// Searches the <c>PATH</c> directories and returns the file name of the first executable
    /// whose name starts with the specified prefix.
    /// </summary>
    /// <param name="partial">The prefix to match against executable file names.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The file name (without directory) of the first matching executable, or <see langword="null"/> if none is found.</returns>
    public async Task<string?> FirstThatStartsWithAsync(string partial, CancellationToken cancellationToken = default)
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

    /// <summary>
    /// Searches the <c>PATH</c> directories and returns all executables
    /// whose names start with the specified prefix.
    /// </summary>
    /// <param name="partial">The prefix to match against executable file names.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A collection of full paths for all matching executables found in <c>PATH</c>.</returns>
    public async Task<IEnumerable<string>> WhereStartsWithAsync(string partial, CancellationToken cancellationToken = default)
    {
        List<string> commands = [];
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
                    commands.Add(Path.GetFileName(cmd));
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist,
                // or we don't have permissions to access it
            }
        }
        return commands;
    }
}