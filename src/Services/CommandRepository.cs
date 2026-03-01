using System.Diagnostics.CodeAnalysis;

namespace Codecrafters.Shell.Services;

public sealed class CommandRepository
{
    private const string PathEnvVariable = "PATH";
    
    [SuppressMessage("Interoperability", "CA1416:Validate platform compatibility")]
    public Task<string?> FirstOrDefaultInPathAsync(string commandName, CancellationToken cancellationToken = default)
    {
        string[] paths = Environment.GetEnvironmentVariable(PathEnvVariable)?.Split(Path.PathSeparator) ?? [];
        foreach (string path in paths)
        {
            try
            {
                string filePath = Path.Combine(path, commandName);
                var unixFile = File.GetUnixFileMode(filePath);
                
                if ((unixFile & UnixFileMode.UserExecute) != 0)
                    return Task.FromResult<string?>(filePath);
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist,
                // or we don't have permissions to access it
            }
        }
        return Task.FromResult<string?>(null);
    }
}