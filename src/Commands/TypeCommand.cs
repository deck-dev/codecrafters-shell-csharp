using System.Diagnostics.CodeAnalysis;

namespace Codecrafters.Shell.Commands;

public sealed record TypeRequest(string? CommandName);

public sealed class TypeCommand
{
    public Task ExecuteAsync(TypeRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CommandName))
        {
            Console.WriteLine("Usage: type <command>");
            return Task.CompletedTask;
        }

        var foundCommand = typeof(CommandNames).GetFields()
            .FirstOrDefault(f => f.GetValue(null)?.ToString() == request.CommandName);

        string msg = "";
        if (foundCommand is not null)
        {
            msg = $"{request.CommandName} is a shell builtin";
        }
        else
        {
            string? fullPath = FirstOrDefaultInPath(request.CommandName);
            msg = string.IsNullOrWhiteSpace(fullPath)
                ? $"{request.CommandName}: not found"
                : $"{request.CommandName} is {fullPath}";
        }

        Console.WriteLine(msg);
        return Task.CompletedTask;
    }
    
    [SuppressMessage("Interoperability", "CA1416:Validate platform compatibility")]
    private static string? FirstOrDefaultInPath(string commandName)
    {
        string[] paths = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        foreach (string path in paths)
        {
            try
            {
                string filePath = Path.Combine(path, commandName);
                var unixFile = File.GetUnixFileMode(filePath);
                
                if ((unixFile & UnixFileMode.UserExecute) != 0)
                {
                    return filePath;
                }
            }
            catch
            {
                // Ignore exceptions, e.g. if the path doesn't exist or we don't have permissions to access it
            }
        }
        return null;
    }
}