// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Echo;

/// <summary>
/// Represents a request to execute the 'echo' command.
/// </summary>
/// <param name="Message">The text message to be echoed to the standard output. Can be null or empty.</param>
/// <remarks>
/// This immutable record encapsulates the parameters for the echo command, which outputs the specified
/// message to the console. If the message is null or empty, the command typically outputs a blank line.
/// </remarks>
public sealed record EchoRequest(string? Message) : IRequest<string>;