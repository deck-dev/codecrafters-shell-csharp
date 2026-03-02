// File documentation: part of the Codecrafters.Shell implementation.
using System.Diagnostics.CodeAnalysis;

namespace Codecrafters.Shell.Services;

// <inheritdoc/>
public sealed class UnixFileStrategy : IFileStrategy
{
    // <inheritdoc/>
    [SuppressMessage("Interoperability", "CA1416:Validate platform compatibility")]
    public Task<string?> FirstOrDefaultAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var unixFile = File.GetUnixFileMode(filePath);
        string? cmd = (unixFile & UnixFileMode.UserExecute) != 0 
            ? filePath 
            : null;
        return  Task.FromResult(cmd);
    }
}