// File documentation: part of the Codecrafters.Shell implementation.

namespace Codecrafters.Shell.Services;

/// <summary>
///     Defines a strategy for searching and retrieving file paths based on a given file path pattern.
/// </summary>
/// <remarks>
///     This interface follows the Strategy pattern, allowing different implementations to provide
///     various file search behaviors (e.g., searching in PATH, current directory, or specific locations).
/// </remarks>
public interface IFileValidator
{
    /// <summary>
    ///     Asynchronously searches for the first file matching the specified file path pattern.
    /// </summary>
    /// <param name="filePath">
    ///     The file path or pattern to search for. Maybe an absolute path, relative path, or search
    ///     pattern.
    /// </param>
    /// <param name="cancellationToken">
    ///     A token to cancel the asynchronous operation. Defaults to
    ///     <see cref="CancellationToken.None" />.
    /// </param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains the full path to the first matching
    ///     file,
    ///     or <c>null</c> if no matching file is found.
    /// </returns>
    Task<string?> ValidateAsync(string filePath, CancellationToken cancellationToken = default);
}