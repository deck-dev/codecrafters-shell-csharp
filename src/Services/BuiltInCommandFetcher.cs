using Codecrafters.Shell.Commands;

namespace Codecrafters.Shell.Services;

public sealed class BuiltInCommandFetcher
{
    /// <summary>
    /// All known builtin command names used for Tab autocompletion.
    /// </summary>
    private static readonly string[] Builtins = CommandNames.List().ToArray();

    /// <summary>
    /// Returns the first builtin command name that starts with <paramref name="partial"/>,
    /// or <see langword="null"/> when no builtin matches.
    /// </summary>
    /// <param name="partial">The user input so far.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The matched builtin name, or <see langword="null"/>.</returns>
    public Task<string?> FirstThatStartsWithAsync(string partial, CancellationToken cancellationToken = default)
    {
        string? result = Builtins.FirstOrDefault(name =>
            name.StartsWith(partial, StringComparison.Ordinal));
        return Task.FromResult(result);
    }
    
    /// <summary>
    /// Returns all builtin command names that start with the specified prefix.
    /// whose names start with the specified prefix.
    /// </summary>
    /// <param name="partial">The prefix to match against executable file names.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A collection of full paths for all matching executables found in <c>PATH</c>.</returns>
    public Task<IEnumerable<string>> WhereStartsWithAsync(string partial, CancellationToken cancellationToken = default)
    {
        var matches = Builtins.Where(name => 
            name.StartsWith(partial, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(matches);
    }
}