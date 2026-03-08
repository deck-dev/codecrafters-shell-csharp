using System.Collections.ObjectModel;

namespace Codecrafters.Shell.Parser;

/// <summary>
///     Represents a fully parsed shell prompt consisting of one or more
///     <see cref="CommandCall" /> instances connected by pipes.
/// </summary>
public class Prompt
{
    private readonly List<CommandCall> _commandCalls = [];

    /// <summary>
    ///     The ordered list of commands in this prompt's pipeline.
    /// </summary>
    public ReadOnlyCollection<CommandCall> Commands => _commandCalls.AsReadOnly();

    /// <summary>
    ///     Appends a <see cref="CommandCall" /> to the pipeline.
    /// </summary>
    /// <param name="command">The parsed command to add.</param>
    public void AddCommand(CommandCall command)
    {
        _commandCalls.Add(command);
    }
}