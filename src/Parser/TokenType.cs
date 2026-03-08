namespace Codecrafters.Shell.Parser;

/// <summary>
///     Classifies the lexical tokens produced by <see cref="PromptLexer" />.
/// </summary>
public enum TokenType
{
    /// <summary>A plain word (command name, argument, or redirection target).</summary>
    Word,

    /// <summary>The <c>&gt;</c> or <c>1&gt;</c> operator — redirect stdout to a file (truncate).</summary>
    RedirectOutput,

    /// <summary>The <c>2&gt;</c> operator — redirect stderr to a file (truncate).</summary>
    RedirectError,

    /// <summary>End-of-input sentinel.</summary>
    Eof,

    /// <summary>The <c>&gt;&gt;</c> or <c>1&gt;&gt;</c> operator — append stdout to a file.</summary>
    AppendOutput,

    /// <summary>The <c>2&gt;&gt;</c> operator — append stderr to a file.</summary>
    AppendError,

    /// <summary>The <c>|</c> operator — pipe stdout of the left command into stdin of the right command.</summary>
    Pipe
}