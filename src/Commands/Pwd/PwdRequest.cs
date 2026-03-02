// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Pwd;

public sealed record PwdRequest : IRequest<string>;