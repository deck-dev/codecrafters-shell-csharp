// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Abstractions;

public interface IRequest;

public interface IRequest<out TResponse> : IRequest;