using Codecrafters.Shell.Commands;
using Codecrafters.Shell.Parser;

namespace Codecrafters.Shell.Services;

/// <summary>
///     Writes a <see cref="CommandOutput" /> to the console or redirects it to a file,
///     according to the redirection metadata on the <see cref="CommandCall" />.
///     Handles <c>&gt;</c>, <c>&gt;&gt;</c>, <c>2&gt;</c>, and <c>2&gt;&gt;</c>.
/// </summary>
public sealed class OutputWriter
{
    /// <summary>
    ///     Writes <paramref name="output" /> to the console and/or a file based on
    ///     the redirection settings of <paramref name="command" />.
    /// </summary>
    public async Task WriteAsync(CommandOutput output, CommandCall command, CancellationToken token)
    {
        if (!command.ShouldBeRedirected)
        {
            WriteToConsole(output.Stdout);
            WriteToConsole(output.Stderr);
            return;
        }

        bool isErrorRedirection = command.RedirectionChannel == RedirectionChannel.Error;

        // Determine which stream goes to the file and which goes to the console.
        string redirected = isErrorRedirection ? output.Stderr : output.Stdout;
        string passthrough = isErrorRedirection ? output.Stdout : output.Stderr;

        await WriteToFileAsync(command.RedirectionTarget, redirected, command.ShouldAppend, token)
            .ConfigureAwait(false);

        WriteToConsole(passthrough);
    }

    private async Task WriteToFileAsync(string path, string content, bool append, CancellationToken ct)
    {
        if (append)
            await File.AppendAllTextAsync(path, content, ct).ConfigureAwait(false);
        else
            await File.WriteAllTextAsync(path, content, ct).ConfigureAwait(false);
    }

    private static void WriteToConsole(string content)
    {
        if (!string.IsNullOrEmpty(content))
            Console.Write(content);
    }
}