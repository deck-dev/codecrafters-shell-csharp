using System.Diagnostics.CodeAnalysis;

namespace Codecrafters.Shell.Services;

/// <summary>
///     Unix/macOS-specific file validator. Checks that the file has the
///     <see cref="UnixFileMode.UserExecute" /> permission set.
/// </summary>
public sealed class UnixFileValidator : IFileValidator
{
    /// <inheritdoc />
    [SuppressMessage("Interoperability", "CA1416:Validate platform compatibility")]
    public Task<string?> ValidateAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var unixFile = File.GetUnixFileMode(filePath);
        string? cmd = (unixFile & UnixFileMode.UserExecute) != 0
            ? filePath
            : null;
        return Task.FromResult(cmd);
    }
}