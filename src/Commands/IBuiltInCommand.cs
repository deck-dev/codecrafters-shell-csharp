namespace Codecrafters.Shell.Commands;

public interface IBuiltInCommand
{
    /// <summary>
    ///     The command name this handler is responsible for (e.g. <c>"echo"</c>, <c>"cd"</c>).
    ///     Return <c>null</c> for the catch-all external command handler.
    /// </summary>
    string CommandName { get; }
}