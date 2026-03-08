namespace Codecrafters.Shell.Services;

/// <summary>
///     Locates external executables by searching the directories listed in the
///     <c>PATH</c> environment variable. Supports exact-name lookup
///     (<see cref="FirstThatMatchAsync" />) and prefix-based search
///     (<see cref="WhereStartsWithAsync" />) for tab-completion.
/// </summary>
public sealed class ExternalCommandFetcher(FileValidatorFactory factory)
{
    private const string PathEnvVariable = "PATH";

    /// <summary>
    ///     Returns the first executable matching the command name found in <c>PATH</c>.
    /// </summary>
    /// <param name="commandName">The command name to locate.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The full path when found; otherwise <see langword="null" />.</returns>
    public async Task<string?> FirstThatMatchAsync(string commandName,
        CancellationToken cancellationToken = default)
    {
        string[] paths = GetSearchPaths();
        var strategy = factory.Create(Environment.OSVersion.Platform);

        foreach (string path in paths)
            try
            {
                string filePath = Path.Combine(path, commandName);
                string? cmd = await strategy.ValidateAsync(filePath, cancellationToken).ConfigureAwait(false);
                if (cmd is not null)
                    return cmd;
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist,
                // or we don't have permissions to access it
            }

        return null;
    }

    /// <summary>
    ///     Searches the <c>PATH</c> directories and returns all executables
    ///     whose names start with the specified prefix.
    /// </summary>
    /// <param name="partial">The prefix to match against executable file names.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A collection of full paths for all matching executables found in <c>PATH</c>.</returns>
    public async Task<IEnumerable<string>> WhereStartsWithAsync(string partial,
        CancellationToken cancellationToken = default)
    {
        List<string> commands = [];
        string[] paths = GetSearchPaths();
        var fileValidator = factory.Create(Environment.OSVersion.Platform);

        foreach (string path in paths)
            try
            {
                string[] filePaths = Directory.GetFiles(path).Where(f =>
                    Path.GetFileName(f).StartsWith(partial, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (filePaths.Length == 0)
                    continue;

                foreach (string filePath in filePaths)
                {
                    string? cmd = await fileValidator.ValidateAsync(filePath, cancellationToken).ConfigureAwait(false);
                    if (cmd is not null)
                        commands.Add(Path.GetFileName(cmd));
                }
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist,
                // or we don't have permissions to access it
            }

        return commands;
    }

    /// <summary>
    ///     Collects all directories from the <c>PATH</c> environment variable across
    ///     <see cref="EnvironmentVariableTarget.Machine" /> (system),
    ///     <see cref="EnvironmentVariableTarget.User" />, and
    ///     <see cref="EnvironmentVariableTarget.Process" /> scopes.
    ///     Duplicates are removed while preserving the first-seen order
    ///     (system → user → process).
    /// </summary>
    /// <returns>A deduplicated array of directory paths.</returns>
    private static string[] GetSearchPaths()
    {
        var dirs = new List<string>();

        foreach (var target in new[]
                 {
                     EnvironmentVariableTarget.Machine,
                     EnvironmentVariableTarget.User,
                     EnvironmentVariableTarget.Process
                 })
        {
            string? value = Environment.GetEnvironmentVariable(PathEnvVariable, target);
            if (string.IsNullOrWhiteSpace(value))
                continue;

            dirs.AddRange(value.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries));
        }

        // Deduplicate while preserving order (case-insensitive on Windows).
        return dirs
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}