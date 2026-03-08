namespace Codecrafters.Shell.Services;

/// <summary>
///     Searches the file system for entries matching a partial path.
///     Used by argument tab-completion to suggest files and directories.
/// </summary>
public sealed class FileSystemFetcher
{
    /// <summary>
    ///     Returns all file-system entries (files and directories) whose names start
    ///     with the given <paramref name="prompt" /> prefix. Each entry is returned as a
    ///     <see cref="FileInfo" /> or <see cref="DirectoryInfo" />, so the caller can
    ///     distinguish files from directories via pattern matching.
    /// </summary>
    /// <param name="prompt">
    ///     The partial path to match. May contain a directory component
    ///     (e.g. <c>subdir/foo</c>) or just a filename prefix.
    /// </param>
    /// <returns>
    ///     An array of <see cref="FileSystemInfo" /> instances matching the prefix.
    /// </returns>
    public FileSystemInfo[] GetEntriesThatStartsWith(string prompt)
    {
        // Split the prompt into a directory part and a filename prefix.
        // If the prompt contains no directory separator, search the current directory.
        string searchDir = Path.GetDirectoryName(prompt) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : Directory.GetCurrentDirectory();
        string searchPattern = Path.GetFileName(prompt);

        // Search the target directory first; if nothing is found, traverse up
        // through parent directories until a match is found or the root is reached.
        var current = new DirectoryInfo(searchDir);
        while (current is not null)
        {
            if (current.Exists)
            {
                var results = current.GetFileSystemInfos($"{searchPattern}*");
                if (results.Length > 0)
                    return results;
            }

            current = current.Parent;
        }

        return [];
    }
}