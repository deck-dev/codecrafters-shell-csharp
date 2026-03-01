using Codecrafters.Shell.Commands.Abstractions;

namespace Codecrafters.Shell.Commands.Cd;

public sealed class CdCommand :  ICommand<CdRequest>
{
    public Task ExecuteAsync(CdRequest request, CancellationToken token)
    {
        try
        {
            Directory.SetCurrentDirectory(request.Path);
        }
        catch (DirectoryNotFoundException)
        {
            Console.WriteLine($"cd: no such file or directory: {request.Path}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"cd: error changing directory: {ex.Message}");
        }

        return Task.CompletedTask;
    }
}