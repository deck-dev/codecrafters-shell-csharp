using System.Diagnostics.CodeAnalysis;
using Codecrafters.Shell.Services;

namespace Codecrafters.Shell.Commands;

public sealed class TypeCommand(CommandRepository commandRepository)
{
    public async Task ExecuteAsync(TypeRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CommandName))
        {
            Console.WriteLine("Usage: type <command>");
            return;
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
            string? fullPath = await commandRepository.FirstOrDefaultInPathAsync(request.CommandName, cancellationToken).ConfigureAwait(false);
            msg = string.IsNullOrWhiteSpace(fullPath)
                ? $"{request.CommandName}: not found"
                : $"{request.CommandName} is {fullPath}";
        }

        Console.WriteLine(msg);
    }
}