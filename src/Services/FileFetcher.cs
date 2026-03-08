namespace Codecrafters.Shell.Services;

public sealed class FileFetcher
{
    public string[] GetFilenamesThatStartsWith(string prompt)
    {
        string currentDir = Directory.GetCurrentDirectory();
        
        // Split the prompt into a directory part and a filename prefix.
        // If the prompt contains no directory separator, search the current directory.
        string searchDir = Path.GetDirectoryName(prompt) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : currentDir;
        string filePrefix = Path.GetFileName(prompt);

        string[] filenames = Directory.Exists(searchDir)
            ? Directory.GetFileSystemEntries(searchDir, $"{filePrefix}*")
            : [];
        return filenames
            .Select(f => Path.GetRelativePath(currentDir, f))
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .ToArray();
    }
}