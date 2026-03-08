﻿using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Commands;

/// <summary>
///     Resolves a command name to its <see cref="IShellCommand" /> handler.
///     Built-in commands are matched by name; unknown commands fall back to the
///     external command handler (does not implement <see cref="IBuiltInCommand" />).
///     Uses lazy initialisation to avoid circular dependency resolution at startup.
/// </summary>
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
            if (cmd is IBuiltInCommand builtinCmd)
                _builtins[builtinCmd.CommandName] = cmd;
            else
                _external = cmd;

        if (_external is null)
            throw new InvalidOperationException("No external (fallback) IShellCommand registered.");
    }
}