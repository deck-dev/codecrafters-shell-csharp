using System.Reflection;
using Codecrafters.Shell.Command;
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
        // Classes ending with "Decorator" are excluded from the scan because they
        // are applied via Scrutor's Decorate below, not as standalone command handlers.
        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes
                .AssignableTo<IShellCommand>()
                .Where(t => !t.Name.EndsWith("Decorator")))
            .AsImplementedInterfaces()
            .WithSingletonLifetime()
        );

        // Wrap every IShellCommand registration with the history decorator.
        // Scrutor applies this to each individual registration so that
        // IEnumerable<IShellCommand> yields decorated instances.
        services.Decorate<IShellCommand, CommandShellHistoryDecorator>();

        services.AddSingleton<CommandResolver>();
        services.AddSingleton<PipelineExecutor>();

        // Tab-completion services.
        services.AddSingleton<CommandCompletion>();
        services.AddSingleton<ArgumentCompletion>();
    }

    /// <summary>
    ///     Extracts the command names from all built-in <see cref="IShellCommand" />
    ///     implementations (those with a non-null <see cref="IShellCommand.CommandName" />).
    /// </summary>
    /// <param name="commands">The registered shell commands.</param>
    /// <returns>The command names of every built-in handler.</returns>
    public static IEnumerable<string> GetBuiltInCommandNames(this IEnumerable<IShellCommand> commands)
    {
        return commands
            .Where(cmd => cmd.CommandName is not null)
            .Select(cmd => cmd.CommandName!);
    }
}