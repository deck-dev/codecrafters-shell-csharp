// File documentation: part of the Codecrafters.Shell implementation.
namespace Codecrafters.Shell.Commands;

public static class CommandNames
{
    public const string Type = "type";
    public const string Echo = "echo";
    public const string Pwd = "pwd";
    public const string Cd = "cd";
    public const string Exit = "exit";

    public static IEnumerable<string> List()
    {
        yield return Type;
        yield return Echo;
        yield return Pwd;
        yield return Cd;
        yield return Exit;
    }
}