using System.Reflection;
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Commands.External;
using Codecrafters.Shell.Parser;
using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Extensions;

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
    
    public static async Task ExecuteWithOutputAsync<TRequest>(this CommandMediator mediator, TRequest request, Prompt prompt, CancellationToken token)
        where TRequest : IRequest<string>
    {
        string content = await mediator.ExecuteAsync<TRequest, string>(request, token).ConfigureAwait(false);
        if (prompt.HasInputRedirection)
        {
            bool isErrorRedirection = prompt.RedirectionType == RedirectionType.Error;
            bool isExternalRequest = request is ExternalRequest;

            if (!isErrorRedirection)
            {
                if (!isExternalRequest)
                {
                    await File.WriteAllTextAsync(prompt.TextToRedirect!, content, token).ConfigureAwait(false);
                    return;
                }
            }
            else if (!isExternalRequest)
                await File.WriteAllTextAsync(prompt.TextToRedirect!, string.Empty, token).ConfigureAwait(false);
        }

        if (!string.IsNullOrWhiteSpace(content))
            Console.Write(content);
    }
}
