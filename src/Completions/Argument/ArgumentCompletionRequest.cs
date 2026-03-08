using System.Text;
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Completions.Argument;

public sealed record ArgumentCompletionRequest(StringBuilder Input, string Prompt, ConsoleKey LastKey) 
    : IRequest<ArgumentCompletionResponse>;