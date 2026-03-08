using Codecrafters.Shell.Commands;

namespace Codecrafters.Shell.Services;

public sealed class BuiltInCommandFetcher
{
    /// <summary>
    /// All known builtin command names used for Tab autocompletion.
    /// </summary>
    private static readonly string[] Builtins = CommandNames.List().ToArray();
    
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