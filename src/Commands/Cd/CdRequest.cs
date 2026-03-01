using Codecrafters.Shell.Commands.Abstractions;

namespace Codecrafters.Shell.Commands.Cd;

public sealed record CdRequest(string Path) : IRequest;