namespace Codecrafters.Shell.Services;

/// <summary>
///     Windows-specific file validator. Checks that the file has a recognized
///     executable extension (<c>.exe</c>, <c>.cmd</c>, <c>.bat</c>, <c>.com</c>)
///     and exists on disk.
/// </summary>
internal class WindowsFileValidator : IFileValidator
{
    /// <inheritdoc />
    public Task<string?> ValidateAsync(string filePath, CancellationToken cancellationToken = default)
    {
        // In Windows, we can execute files with .exe, .cmd, .bat, .com extensions.
        string[] executableExtensions = [".exe", ".cmd", ".bat", ".com"];
        bool isValid = executableExtensions.Any(ext
            => Path.GetExtension(filePath).Equals(ext) && File.Exists(filePath));
        string? cmd = isValid ? Path.GetFileNameWithoutExtension(filePath) : null;
        return Task.FromResult(cmd);
    }
}