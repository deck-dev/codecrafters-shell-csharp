using System.Text;
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Completions.Command;

public sealed record CommandCompletionRequest(StringBuilder Input, string Prompt, ConsoleKey LastKey) 
    : IRequest<CommandCompletionResponse>;