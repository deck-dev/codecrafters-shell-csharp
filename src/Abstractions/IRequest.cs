namespace Codecrafters.Shell.Abstractions;

public interface IRequest;

public interface IRequest<out TResponse> : IRequest;