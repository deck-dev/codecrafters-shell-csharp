// File documentation: part of the Codecrafters.Shell implementation.

using Codecrafters.Shell.Commands.External;
using Codecrafters.Shell.Parser;
using Microsoft.Extensions.DependencyInjection;

namespace Codecrafters.Shell.Abstractions;

public sealed class CommandMediator(IServiceProvider provider)
{
    /// <summary>
    /// Resolves and executes a command handler for a request without a response.
    /// </summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <param name="request">The request instance.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task representing command execution.</returns>
    public Task ExecuteAsync<TRequest>(
        TRequest request,
        CancellationToken ct)
        where TRequest : IRequest
    {
        var handler = provider
            .GetRequiredService<ICommand<TRequest>>();

        return handler.ExecuteAsync(request, ct);
    }

    /// <summary>
    /// Resolves and executes a command handler for a request with a response.
    /// </summary>
    /// <typeparam name="TRequest">The request type.</typeparam>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="request">The request instance.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that returns the command response.</returns>
    public Task<TResponse> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        CancellationToken ct)
        where TRequest : IRequest<TResponse>
    {
        var handler = provider
            .GetRequiredService<ICommand<TRequest, TResponse>>();

        return handler.ExecuteAsync(request, ct);
    }
}
