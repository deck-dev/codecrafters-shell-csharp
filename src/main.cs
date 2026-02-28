class Program
{
private static class Commands
    {
        public const string Type = "type";
        public const string Echo = "echo";
        public const string Exit = "exit";
    }

    static void Main()
    {
        bool running = true;
        while(running)
        {
            Console.Write("$ ");
            var prompt = Console.ReadLine();

            var tokens = prompt?.Split(' ');
            var command = tokens?.FirstOrDefault();
            switch(command)
            {
                case Commands.Type:
                    if (tokens is null || tokens.Length < 2)
                    {
                        Console.WriteLine("Usage: type <command>");
                        break;
                    }
                    var commandType = tokens[1];
                    var foundCommand = typeof(Commands).GetFields()
                        .FirstOrDefault(f => f.GetValue(null)?.ToString() == commandType);
                    if (foundCommand != null)
                        Console.WriteLine($"{commandType} is a shell builtin");
                    else
                        Console.WriteLine($"{commandType}: not found");
                    break;
                case Commands.Echo:
                    Console.WriteLine(prompt?.Substring(Commands.Echo.Length)?.TrimStart());
                    break;
                case Commands.Exit:
                    running = false;
                    break;
                default:
                    Console.WriteLine($"{prompt}: command not found");
                    break;
            }
        }
    }
}
