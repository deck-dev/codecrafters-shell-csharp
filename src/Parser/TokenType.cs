// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Parser;

public enum TokenType
{
    String,
    RedirectOutput,
    RedirectError,
    Eof,
    AppendOutput,
    AppendError
}