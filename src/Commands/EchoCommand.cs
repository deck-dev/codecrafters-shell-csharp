namespace Codecrafters.Shell.Commands;

public sealed record EchoRequest(string? Message);

public sealed class EchoCommand
{
    public Task ExecuteAsync(EchoRequest request, CancellationToken cancellationToken = default)
    {
        if(string.IsNullOrWhiteSpace(request.Message))
            return Task.CompletedTask;
        
        Console.WriteLine(request.Message);
        return Task.CompletedTask;
    }
}