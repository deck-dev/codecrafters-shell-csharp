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
        Console.WriteLine(foundCommand != null
            ? $"{request.CommandName} is a shell builtin"
            : $"{request.CommandName}: not found");
        
        return Task.CompletedTask;
    }
}