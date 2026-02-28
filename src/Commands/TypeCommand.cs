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

    private static string? FirstOrDefaultInPath(string commandName)
    {
        string[] paths = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator) ?? [];
        foreach (string path in paths)
        {
            var fileInfos = new DirectoryInfo(path).GetFiles(commandName, SearchOption.TopDirectoryOnly);
            var file = fileInfos.FirstOrDefault(f =>
            {
                var fileInfo = new FileInfo(Path.Combine(path, f.Name));
                var attributes = fileInfo.Attributes;
                return !attributes.HasFlag(FileAttributes.Directory) && attributes.HasFlag(FileAttributes.Normal);
            });
            return file?.FullName;
        }
        return null;
    }
}