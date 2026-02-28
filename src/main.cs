class Program
{
private static class Commands
    {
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

            var command = prompt?.Split(' ').FirstOrDefault();
            switch(command)
            {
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
