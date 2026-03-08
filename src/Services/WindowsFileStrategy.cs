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
        bool isValid = executableExtensions.Any(ext
            => Path.GetExtension(filePath).Equals(ext) && File.Exists(filePath));
        string? cmd = isValid ? Path.GetFileNameWithoutExtension(filePath) : null;
        return Task.FromResult(cmd);
    }
}