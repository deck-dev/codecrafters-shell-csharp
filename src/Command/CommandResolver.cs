using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Command;

/// <summary>
///     Resolves a command name to its <see cref="IShellCommand" /> handler.
///     Built-in commands are matched by <see cref="IShellCommand.CommandName" />;
///     unknown commands fall back to the external handler whose
///     <see cref="IShellCommand.CommandName" /> is <c>null</c>.
///     Uses lazy initialization to avoid circular dependency resolution at startup.
/// </summary>
/// <remarks>
///     Each <see cref="IShellCommand" /> resolved from DI is already decorated with
///     <see cref="CommandShellHistoryDecorator" /> via Scrutor's
///     <c>Decorate</c>, so the resolver does not need to wrap commands itself.
/// </remarks>
public sealed class CommandResolver(IServiceProvider serviceProvider)
{
    private Dictionary<string, IShellCommand>? _builtins;
    private IShellCommand? _external;

    /// <summary>
    ///     Returns the <see cref="IShellCommand" /> responsible for the given
    ///     <paramref name="commandName" />. Falls back to the external command handler
    ///     when no built-in matches.
    /// </summary>
    public IShellCommand Resolve(string commandName)
    {
        EnsureInitialised();
        return _builtins!.TryGetValue(commandName, out var handler) ? handler : _external!;
    }

    private void EnsureInitialised()
    {
        if (_builtins is not null)
            return;

        _builtins = new Dictionary<string, IShellCommand>(StringComparer.OrdinalIgnoreCase);

        foreach (var cmd in serviceProvider.GetServices<IShellCommand>())
            if (cmd.CommandName is not null)
                _builtins[cmd.CommandName] = cmd;
            else
                _external = cmd;

        if (_external is null)
            throw new InvalidOperationException("No external (fallback) IShellCommand registered.");
    }
}
