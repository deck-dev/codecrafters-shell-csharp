using Codecrafters.Shell.Commands.Abstractions;

namespace Codecrafters.Shell.Commands.Pwd;

public class PwdCommand : ICommand<PwdRequest>
{
    public Task ExecuteAsync(PwdRequest request, CancellationToken token)
    {
        Console.WriteLine(Directory.GetCurrentDirectory());
        return Task.CompletedTask;
    }
}