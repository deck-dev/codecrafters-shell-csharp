// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Commands.External;

public sealed record ExternalRequest(
    string CommandName,
    IEnumerable<string> Arguments,
    RedirectionType RedirectionType,
    string? TextToRedirect) : IRequest<string>;
