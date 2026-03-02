using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Pwd;

public sealed record PwdRequest : IRequest<string>;