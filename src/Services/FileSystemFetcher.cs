namespace Codecrafters.Shell.Services;

public sealed class FileSystemFetcher
{
    public string[] GetEntriesThatStartsWith(string prompt)
    {
        string currentDir = Directory.GetCurrentDirectory();
        
        // Split the prompt into a directory part and a filename prefix.
        // If the prompt contains no directory separator, search the current directory.
        string searchDir = Path.GetDirectoryName(prompt) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : currentDir;
        string filePrefix = Path.GetFileName(prompt);

        string[] entries = Directory.Exists(searchDir)
            ? Directory.GetFileSystemEntries(searchDir, $"{filePrefix}*")
            : [];
        return entries
            .Select(f =>
            {
                string relative = Path.GetRelativePath(currentDir, f);
                // Append a trailing separator for directories so the caller can
                // distinguish folders from files (and continue tab-completing into them).
                return Directory.Exists(f) ? relative + Path.DirectorySeparatorChar : relative;
            })
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .ToArray();
    }
}