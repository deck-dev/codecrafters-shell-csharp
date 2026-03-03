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
    /// Handles builtin commands that only produce standard output. For external commands that produce both stdout and stderr, use ExecuteWithOutputAndErrorAsync instead.
    /// </summary>
    /// <typeparam name="TRequest">The command request type implementing IRequest&lt;string&gt;.</typeparam>
    /// <param name="mediator">Command mediator used to execute the request.</param>
    /// <param name="request">Command request instance.</param>
    /// <param name="prompt">Parsed prompt containing redirection metadata (target file and append flag).</param>
    /// <param name="token">Cancellation token.</param>
    public static async Task ExecuteWithOutputRedirectionAsync<TRequest>(this CommandMediator mediator, TRequest request, Prompt prompt, CancellationToken token)
        where TRequest : IRequest<string>
    {
        string content = await mediator.ExecuteAsync<TRequest, string>(request, token).ConfigureAwait(false);
        if (prompt.ShouldBeRedirected)
        {
            bool isErrorRedirection = prompt.RedirectionChannel == RedirectionChannel.Error;

            if (!isErrorRedirection)
            {
                // Builtins only expose stdout, so for 1>/ > we write their output and suppress console printing.
                if(prompt.Append)
                    await File.AppendAllTextAsync(prompt.Target!, content, token).ConfigureAwait(false);
                else
                    await File.WriteAllTextAsync(prompt.Target!, content, token).ConfigureAwait(false);
                return;
            }
            // Builtins have no stderr channel here, so 2> creates/truncates the file as empty.
            else
            {
                if(prompt.Append)
                    await File.AppendAllTextAsync(prompt.Target!, string.Empty, token).ConfigureAwait(false);
                else
                    await File.WriteAllTextAsync(prompt.Target!, string.Empty, token).ConfigureAwait(false);
            }
        }

        if (!string.IsNullOrWhiteSpace(content))
            Console.Write(content);
    }
    
    /// <summary>
    /// Executes an external command request and applies shell redirection semantics for both stdout and stderr.
    /// External commands can produce both output and error streams, which are handled according to redirection rules.
    /// </summary>
    /// <param name="mediator">Command mediator used to execute the request.</param>
    /// <param name="request">External command request containing command name, arguments, and optional redirection channel.</param>
    /// <param name="prompt">Parsed prompt containing redirection metadata (target file and append flag).</param>
    /// <param name="token">Cancellation token.</param>
    public static async Task ExecuteWithOutputAndErrorRedirectionAsync(this CommandMediator mediator, ExternalRequest request, Prompt prompt, CancellationToken token)
    {
        ExternalResponse response = await mediator.ExecuteAsync<ExternalRequest, ExternalResponse>(request, token).ConfigureAwait(false);
        
        if (prompt.ShouldBeRedirected)
        {
            bool isErrorRedirection = prompt.RedirectionChannel == RedirectionChannel.Error;

            if (!isErrorRedirection)
            {
                // Redirect stdout to file (1> or >)
                if (!string.IsNullOrWhiteSpace(response.OutputText))
                {
                    if (prompt.Append)
                        await File.AppendAllTextAsync(prompt.Target!, response.OutputText, token).ConfigureAwait(false);
                    else
                        await File.WriteAllTextAsync(prompt.Target!, response.OutputText, token).ConfigureAwait(false);
                }
                else if (!prompt.Append)
                {
                    // Truncate file even if there's no output
                    await File.WriteAllTextAsync(prompt.Target!, string.Empty, token).ConfigureAwait(false);
                }
                
                // Write stderr to console
                if (!string.IsNullOrWhiteSpace(response.ErrorText))
                    Console.Write(response.ErrorText);
            }
            else
            {
                // Redirect stderr to file (2>)
                if (!string.IsNullOrWhiteSpace(response.ErrorText))
                {
                    if (prompt.Append)
                        await File.AppendAllTextAsync(prompt.Target!, response.ErrorText, token).ConfigureAwait(false);
                    else
                        await File.WriteAllTextAsync(prompt.Target!, response.ErrorText, token).ConfigureAwait(false);
                }
                else if (!prompt.Append)
                {
                    // Truncate file even if there's no error output
                    await File.WriteAllTextAsync(prompt.Target!, string.Empty, token).ConfigureAwait(false);
                }
                
                // Write stdout to console
                if (!string.IsNullOrWhiteSpace(response.OutputText))
                    Console.Write(response.OutputText);
            }
        }
        else
        {
            // No redirection - write both stdout and stderr to console
            if (!string.IsNullOrWhiteSpace(response.OutputText))
                Console.Write(response.OutputText);
            if (!string.IsNullOrWhiteSpace(response.ErrorText))
                Console.Write(response.ErrorText);
        }
    }
}
