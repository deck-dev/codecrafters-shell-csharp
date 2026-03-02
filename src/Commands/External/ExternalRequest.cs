using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.External;

public sealed record ExternalRequest(string CommandName, IEnumerable<string> Arguments) : IRequest<string>;