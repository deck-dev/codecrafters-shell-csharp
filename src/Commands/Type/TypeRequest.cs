// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Type;

public sealed record TypeRequest(string? CommandName) : IRequest<string>;