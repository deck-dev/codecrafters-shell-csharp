// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;

namespace Codecrafters.Shell.Commands.Pwd;

public class PwdCommand : ICommand<PwdRequest, string>
{
    public Task<string> ExecuteAsync(PwdRequest request, CancellationToken token)
    {
        string curDir = Directory.GetCurrentDirectory();
        return Task.FromResult($"{curDir}\n");
    }
}