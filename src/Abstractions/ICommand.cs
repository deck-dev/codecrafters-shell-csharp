// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Abstractions;

public interface ICommand<in TRequest> where TRequest : IRequest
{
    /// <summary>
    /// Executes the command for the provided request.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="token">The cancellation token.</param>
    Task ExecuteAsync(TRequest request, CancellationToken token);
}

public interface ICommand<in TRequest, TResponse> where TRequest : IRequest<TResponse>
{
    /// <summary>
    /// Executes the command for the provided request and returns a response.
    /// </summary>
    /// <param name="request">The command request.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The command response.</returns>
    Task<TResponse> ExecuteAsync(TRequest request, CancellationToken token);
}
