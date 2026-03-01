using Codecrafters.Shell.Commands.Abstractions;

namespace Codecrafters.Shell.Commands.Echo;

public sealed record EchoRequest(string? Message) : IRequest;