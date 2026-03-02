// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Parser;

public sealed record Prompt(string Command, IEnumerable<string> Arguments, RedirectionType RedirectionType, string? TextToRedirect)
{
    public bool HasInputRedirection => !string.IsNullOrWhiteSpace(TextToRedirect);
}

public enum RedirectionType
{
    Output,
    Error
}