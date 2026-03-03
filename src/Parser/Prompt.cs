// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Parser;

public sealed record Prompt(
    string Command, 
    IEnumerable<string> Arguments, 
    RedirectionChannel RedirectionChannel, 
    string? Target, 
    bool Append)
{
    public bool ShouldBeRedirected => !string.IsNullOrWhiteSpace(Target);
}