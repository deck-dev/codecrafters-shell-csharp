// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Parser;

public sealed record Prompt(string Command, IEnumerable<string> Arguments, RedirectionIO RedirectionIo, string? TextToRedirect, bool Append)
{
    public bool HasInputRedirection => !string.IsNullOrWhiteSpace(TextToRedirect);
}