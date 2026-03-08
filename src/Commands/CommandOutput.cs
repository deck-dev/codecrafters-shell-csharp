namespace Codecrafters.Shell.Commands;

/// <summary>
///     Unified response type returned by all shell commands (built-in and external).
///     Captures both standard output and standard error text, plus a flag to signal
///     that the shell should terminate.
/// </summary>
/// <param name="Stdout">Text written to standard output. May be empty.</param>
/// <param name="Stderr">Text written to standard error. May be empty.</param>
/// <param name="IsTerminating">
///     When <c>true</c>, the shell loop should stop after this command completes
///     (e.g. the <c>exit</c> command).
/// </param>
public sealed record CommandOutput(
    string Stdout = "",
    string Stderr = "",
    bool IsTerminating = false);