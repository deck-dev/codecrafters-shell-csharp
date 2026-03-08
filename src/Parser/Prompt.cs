// File documentation: part of the Codecrafters.Shell implementation.

using System.Collections.ObjectModel;
using Codecrafters.Shell.Parser.Exceptions;

namespace Codecrafters.Shell.Parser;

public class Prompt
{
    private readonly List<CommandCall> _commandCalls = [];

    public ReadOnlyCollection<CommandCall> Commands => _commandCalls.AsReadOnly();

    public void AddCommand(CommandCall command)
    {
        _commandCalls.Add(command);
    }
}

public class CommandCall(string commandName)
{
    private readonly List<string> _arguments = [];

    public string CommandName { get; init; } = commandName;

    public ReadOnlyCollection<string> Arguments => _arguments.AsReadOnly();

    public RedirectionChannel RedirectionChannel { get; private set; }

    public string RedirectionTarget { get; private set; } = string.Empty;

    public bool ShouldAppend { get; private set; }

    public bool ShouldBeRedirected => !string.IsNullOrWhiteSpace(RedirectionTarget);

    public void AddArgument(string argument)
    {
        _arguments.Add(argument);
    }

    public void SetRedirection(TokenType redirectionType, string redirectionTarget)
    {
        RedirectionChannel = redirectionType switch
        {
            TokenType.RedirectError => RedirectionChannel.Error,
            TokenType.RedirectOutput => RedirectionChannel.Output,
            TokenType.AppendError => RedirectionChannel.Error,
            TokenType.AppendOutput => RedirectionChannel.Output,
            _ => throw new PromptParserException($"Unexpected redirection token '{redirectionType}'")
        };
        ShouldAppend = redirectionType is TokenType.AppendError or TokenType.AppendOutput;
        RedirectionTarget = redirectionTarget;
    }
}