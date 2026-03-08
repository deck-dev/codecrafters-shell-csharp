using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Services;

/// <summary>
///     Provides builtin command name lookups for Tab autocompletion.
///     Uses <see cref="IServiceProvider" /> to lazily resolve
///     <see cref="IShellCommand" /> instances, avoiding a circular dependency
///     at construction time.
/// </summary>
public sealed class BuiltInCommandFetcher(IServiceProvider serviceProvider)
{
    /// <summary>
    ///     Returns all builtin command names that start with the specified prefix.
    /// </summary>
    /// <param name="partial">The prefix to match against builtin command names.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Builtin command names matching the prefix.</returns>
    public Task<IEnumerable<string>> WhereStartsWithAsync(string partial, CancellationToken cancellationToken = default)
    {
        var commands = serviceProvider.GetServices<IShellCommand>();
        var builtins = commands.GetBuiltInCommandNames();
        var matches = builtins.Where(cmd =>
            cmd.StartsWith(partial, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(matches);
    }
}