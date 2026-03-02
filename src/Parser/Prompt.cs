namespace Codecrafters.Shell.Parser;

public sealed record Prompt(string Command, IEnumerable<string> Arguments, string? InputRedirection)
{
    public bool HasInputRedirection => !string.IsNullOrWhiteSpace(InputRedirection);
}