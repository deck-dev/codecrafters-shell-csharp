using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Commands.Abstractions;

public static class CommandExtensions
{
    /// <summary>
    /// Registers command mediator and command handlers from the provided assembly.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    /// <param name="assembly">The assembly containing command types.</param>
    public static void RegisterCommands(this IServiceCollection services, Assembly assembly)
    {
        services.AddSingleton<CommandMediator>();
        services.Scan(scan => scan
            .FromAssemblies(assembly)
            .AddClasses(classes => classes.AssignableTo(typeof(ICommand<>)))
            .AsImplementedInterfaces()
            .WithTransientLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommand<,>)))
            .AsImplementedInterfaces()
            .WithTransientLifetime()
        );
    }
}
