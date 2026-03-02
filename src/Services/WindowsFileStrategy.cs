// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Services;

// <inheritdoc/>
internal class WindowsFileStrategy : IFileStrategy
{
    // <inheritdoc/>
    public Task<string?> FirstOrDefaultAsync(string filePath, CancellationToken cancellationToken = default)
    {
        // In Windows, we can execute files with .exe, .cmd, .bat, .com extensions.
        string[] executableExtensions = [".exe", ".cmd", ".bat", ".com"];
        string? cmd = executableExtensions
            .Select(ext => filePath + ext)
            .FirstOrDefault(File.Exists);
        return Task.FromResult(cmd);
    }
}