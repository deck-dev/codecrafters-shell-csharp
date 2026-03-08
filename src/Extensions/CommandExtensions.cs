using System.Reflection;
using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Completions;
using Codecrafters.Shell.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Extensions;

/// <summary>
///     DI registration helpers and <see cref="IShellCommand" /> extension methods.
/// </summary>
public static class CommandExtensions
{
    /// <summary>
    ///     Registers all <see cref="IShellCommand" /> implementations,
    ///     <see cref="CommandResolver" />, <see cref="PipelineExecutor" />,
    ///     and tab-completion services from the provided assembly.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="assembly">The assembly containing command types.</param>
    public static void RegisterShellCommands(this IServiceCollection services, Assembly assembly)
    {
        // Register all IShellCommand implementations for the pipeline architecture.
        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes.AssignableTo<IShellCommand>())
            .AsImplementedInterfaces()
            .WithSingletonLifetime()
        );

        services.AddSingleton<CommandResolver>();
        services.AddSingleton<PipelineExecutor>();

        // Tab-completion services.
        services.AddSingleton<CommandCompletion>();
        services.AddSingleton<ArgumentCompletion>();
    }

    /// <summary>
    ///     Extracts the command names from all <see cref="IBuiltInCommand" />
    ///     implementations in the given collection.
    /// </summary>
    /// <param name="commands">The registered shell commands.</param>
    /// <returns>The command names of every built-in handler.</returns>
    public static IEnumerable<string> GetBuiltInCommandNames(this IEnumerable<IShellCommand> commands)
    {
        return commands
            .Where(c => c is IBuiltInCommand)
            .Cast<IBuiltInCommand>()
            .Select(cmd => cmd.CommandName);
    }
}