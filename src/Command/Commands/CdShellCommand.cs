﻿using Codecrafters.Shell.History;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Command.Commands;

/// <summary>
///     Shell command handler for <c>cd</c>. Changes the current working directory.
///     Error messages are returned via stderr.
/// </summary>
public sealed class CdShellCommand : IShellCommand
{
    /// <inheritdoc />
    public string CommandName => "cd";

    /// <inheritdoc />
    public Task<CommandOutput> ExecuteAsync(CommandCall command, string? pipedInput, CancellationToken token)
    {
        string path = string.Join(" ", command.Arguments);

        try
        {
            if (path.Contains('~'))
            {
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                path = path.Replace("~", home);
            }

            Directory.SetCurrentDirectory(path);
        }
        catch (DirectoryNotFoundException)
        {
            return Task.FromResult(new CommandOutput(Stderr: $"cd: no such file or directory: {path}\n"));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new CommandOutput(Stderr: $"cd: error changing directory: {ex.Message}\n"));
        }

        return Task.FromResult(new CommandOutput());
    }
}