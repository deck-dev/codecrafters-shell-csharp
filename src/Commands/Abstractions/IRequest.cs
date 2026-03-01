namespace Codecrafters.Shell.Commands.Abstractions;

public interface IRequest;

public interface IRequest<out TResponse> : IRequest;