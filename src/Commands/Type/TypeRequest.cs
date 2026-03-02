using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Type;

public sealed record TypeRequest(string? CommandName) : IRequest<string>;