namespace Codecrafters.Shell.Parser;

/// <summary>
///     Identifies the target stream for shell I/O redirection.
/// </summary>
public enum RedirectionChannel
{
    /// <summary>Standard output (file descriptor 1).</summary>
    Output,

    /// <summary>Standard error (file descriptor 2).</summary>
    Error
}