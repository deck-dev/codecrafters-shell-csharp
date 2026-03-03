// File documentation: part of the Codecrafters.Shell implementation.
using Codecrafters.Shell.Abstractions;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Commands.Type;

public sealed class TypeCommand(ExternalCommandFetcher externalCommandFetcher) : ICommand<TypeRequest, string>
{
    /// <summary>
    /// Resolves the command name as builtin or executable and writes the result.
    /// </summary>
    /// <param name="request">The command request containing the command name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing command execution.</returns>
    public async Task<string> ExecuteAsync(TypeRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CommandName))
        {
            Console.WriteLine("Usage: type <command>");
            return string.Empty;
        }

        var foundCommand = typeof(CommandNames).GetFields()
            .FirstOrDefault(f => f.GetValue(null)?.ToString() == request.CommandName);

        string msg;
        if (foundCommand is not null)
        {
            msg = $"{request.CommandName} is a shell builtin";
        }
        else
        {
            string? fullPath = await externalCommandFetcher.FirstOrDefaultInPathAsync(request.CommandName, cancellationToken)
                .ConfigureAwait(false);
            msg = string.IsNullOrWhiteSpace(fullPath)
                ? $"{request.CommandName}: not found"
                : $"{request.CommandName} is {fullPath}";
        }
        return $"{msg}\n";
    }
}
