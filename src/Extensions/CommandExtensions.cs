// File documentation: part of the Codecrafters.Shell implementation.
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
    
    /// <summary>
    /// Executes a command request and applies shell redirection semantics before writing visible output to console.
    /// </summary>
    /// <typeparam name="TRequest">The command request type.</typeparam>
    /// <param name="mediator">Command mediator used to execute the request.</param>
    /// <param name="request">Command request instance.</param>
    /// <param name="prompt">Parsed prompt containing redirection metadata.</param>
    /// <param name="token">Cancellation token.</param>
    public static async Task ExecuteWithOutputAsync<TRequest>(this CommandMediator mediator, TRequest request, Prompt prompt, CancellationToken token)
        where TRequest : IRequest<string>
    {
        string content = await mediator.ExecuteAsync<TRequest, string>(request, token).ConfigureAwait(false);
        if (prompt.HasInputRedirection)
        {
            bool isErrorRedirection = prompt.RedirectionIo == RedirectionIO.Error;
            bool isExternalRequest = request is ExternalRequest;

            if (!isErrorRedirection)
            {
                // Builtins only expose stdout, so for 1>/ > we write their output and suppress console printing.
                if (!isExternalRequest)
                {
                    if(prompt.Append)
                        await File.AppendAllTextAsync(prompt.TextToRedirect!, content, token).ConfigureAwait(false);
                    else
                        await File.WriteAllTextAsync(prompt.TextToRedirect!, content, token).ConfigureAwait(false);
                    return;
                }
            }
            // Builtins have no stderr channel here, so 2> creates/truncates the file as empty.
            else if (!isExternalRequest)
            {
                if(prompt.Append)
                    await File.AppendAllTextAsync(prompt.TextToRedirect!, string.Empty, token).ConfigureAwait(false);
                else
                    await File.WriteAllTextAsync(prompt.TextToRedirect!, string.Empty, token).ConfigureAwait(false);
            }
        }

        if (!string.IsNullOrWhiteSpace(content))
            Console.Write(content);
    }
}
