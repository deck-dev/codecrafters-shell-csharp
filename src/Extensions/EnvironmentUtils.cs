namespace Codecrafters.Shell.Extensions;

public static class EnvironmentUtils
{
    private static readonly EnvironmentVariableTarget[] Environments =
    [
        EnvironmentVariableTarget.Machine,
        EnvironmentVariableTarget.User,
        EnvironmentVariableTarget.Process
    ];
    
    /// <summary>
    ///     Collects all directories from the <c>PATH</c> environment variable across
    ///     <see cref="EnvironmentVariableTarget.Machine" /> (system),
    ///     <see cref="EnvironmentVariableTarget.User" />, and
    ///     <see cref="EnvironmentVariableTarget.Process" /> scopes.
    ///     Duplicates are removed while preserving the first-seen order
    ///     (system → user → process).
    /// </summary>
    /// <returns>A deduplicated array of directory paths.</returns>
    public static string[] GetSearchPaths()
    {
        var dirs = new List<string>();

        foreach (var target in Environments)
        {
            string? value = Environment.GetEnvironmentVariable("PATH", target);
            if (string.IsNullOrWhiteSpace(value))
                continue;

            dirs.AddRange(value.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries));
        }

        // Deduplicate while preserving order (case-insensitive on Windows).
        return dirs
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string? FirstOrDefault(string variableName)
    {
        return Environments
            .Select(target => Environment.GetEnvironmentVariable(variableName, target))
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }
}