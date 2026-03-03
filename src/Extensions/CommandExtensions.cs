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

            // Builtins only expose stdout: for 1>/> write output to file; for 2> write empty file (no stderr channel).
            string fileContent = isErrorRedirection ? string.Empty : content;
            await WriteToFileAsync(prompt.Target!, fileContent, prompt.Append, token);

            if (!isErrorRedirection)
                return;
        }

        WriteToConsole(content);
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
        var response = await mediator.ExecuteAsync<ExternalRequest, ExternalResponse>(request, token).ConfigureAwait(false);

        bool isErrorRedirection = prompt is { ShouldBeRedirected: true, RedirectionChannel: RedirectionChannel.Error };
        bool isOutputRedirection = prompt.ShouldBeRedirected && !isErrorRedirection;

        string redirected = isOutputRedirection ? response.OutputText : response.ErrorText;
        string passthrough = isOutputRedirection ? response.ErrorText : response.OutputText;

        if (prompt.ShouldBeRedirected)
            await WriteToFileAsync(prompt.Target!, redirected, prompt.Append, token);

        WriteToConsole(prompt.ShouldBeRedirected ? passthrough : response.OutputText);
        if (!prompt.ShouldBeRedirected)
            WriteToConsole(response.ErrorText);
    }

    private static async Task WriteToFileAsync(string path, string content, bool append, CancellationToken ct)
    {
        if (append)
            await File.AppendAllTextAsync(path, content, ct).ConfigureAwait(false);
        else
            await File.WriteAllTextAsync(path, content, ct).ConfigureAwait(false);
    }

    private static void WriteToConsole(string content)
    {
        if (!string.IsNullOrWhiteSpace(content))
            Console.Write(content);
    }
}
