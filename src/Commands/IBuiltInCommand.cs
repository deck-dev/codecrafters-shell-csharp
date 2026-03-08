namespace Codecrafters.Shell.Commands;

/// <summary>
///     Marker interface implemented by shell commands that are built into the shell
///     (e.g. <c>echo</c>, <c>cd</c>, <c>type</c>). Used by <see cref="CommandResolver" />
///     to distinguish built-in handlers from the external (fallback) handler.
/// </summary>
public interface IBuiltInCommand
{
    /// <summary>
    ///     The command name this built-in handler is responsible for
    ///     (e.g. <c>"echo"</c>, <c>"cd"</c>).
    /// </summary>
    string CommandName { get; }
}