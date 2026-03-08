using System.Collections.ObjectModel;
using Codecrafters.Shell.Parser.Exceptions;

namespace Codecrafters.Shell.Parser;

/// <summary>
///     A single command invocation within a pipeline, holding the command name,
///     its positional arguments, and optional redirection metadata.
/// </summary>
public class CommandCall(string commandName)
{
    private readonly List<string> _arguments = [];

    /// <summary>
    ///     The command name (e.g. <c>"echo"</c>, <c>"cat"</c>).
    /// </summary>
    public string CommandName { get; init; } = commandName;

    /// <summary>
    ///     The positional arguments passed to the command.
    /// </summary>
    public ReadOnlyCollection<string> Arguments => _arguments.AsReadOnly();

    /// <summary>
    ///     The target stream for redirection (<see cref="Parser.RedirectionChannel.Output" />
    ///     or <see cref="Parser.RedirectionChannel.Error" />).
    /// </summary>
    public RedirectionChannel RedirectionChannel { get; private set; }

    /// <summary>
    ///     The file path that output should be redirected to.
    ///     Empty when no redirection is configured.
    /// </summary>
    public string RedirectionTarget { get; private set; } = string.Empty;

    /// <summary>
    ///     <c>true</c> when the redirection operator is <c>&gt;&gt;</c> or <c>2&gt;&gt;</c>
    ///     (append mode); <c>false</c> for <c>&gt;</c> or <c>2&gt;</c> (truncate mode).
    /// </summary>
    public bool ShouldAppend { get; private set; }

    /// <summary>
    ///     <c>true</c> when a redirection target has been set.
    /// </summary>
    public bool ShouldBeRedirected => !string.IsNullOrWhiteSpace(RedirectionTarget);

    /// <summary>
    ///     Appends a positional argument to this command.
    /// </summary>
    /// <param name="argument">The argument value.</param>
    public void AddArgument(string argument)
    {
        _arguments.Add(argument);
    }

    /// <summary>
    ///     Configures the redirection channel, append mode, and target path
    ///     from the given <paramref name="redirectionType" /> token.
    /// </summary>
    /// <param name="redirectionType">
    ///     One of <see cref="TokenType.RedirectOutput" />, <see cref="TokenType.AppendOutput" />,
    ///     <see cref="TokenType.RedirectError" />, or <see cref="TokenType.AppendError" />.
    /// </param>
    /// <param name="redirectionTarget">The file path to redirect to.</param>
    /// <exception cref="Exceptions.PromptParserException">
    ///     Thrown when <paramref name="redirectionType" /> is not a recognised redirection token.
    /// </exception>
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