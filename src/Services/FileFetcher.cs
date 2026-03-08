namespace Codecrafters.Shell.Services;

public sealed class FileFetcher
{
    public string[] GetFilenamesThatStartsWith(string prompt)
    {
        // Split the prompt into a directory part and a filename prefix.
        // If the prompt contains no directory separator, search the current directory.
        string searchDir = Path.GetDirectoryName(prompt) is { Length: > 0 } dir
            ? Path.GetFullPath(dir)
            : Directory.GetCurrentDirectory();
        string filePrefix = Path.GetFileName(prompt);

        string[] filenames = Directory.Exists(searchDir)
            ? Directory.GetFiles(searchDir, $"{filePrefix}*")
            : [];
        return filenames.Select(Path.GetFileName).Where(f => !string.IsNullOrWhiteSpace(f)).ToArray()!;
    }
}