using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Commands.Pwd;

/// <summary>
///     Shell command handler for <c>pwd</c>. Outputs the current working directory.
/// </summary>
public sealed class PwdShellCommand : IShellCommand, IBuiltInCommand
{
    /// <inheritdoc />
    public string CommandName => "pwd";

    /// <inheritdoc />
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        string curDir = Directory.GetCurrentDirectory();
        return Task.FromResult(new CommandOutput($"{curDir}\n"));
    }
}