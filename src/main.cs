class Program
{
    static void Main()
    {
        bool running = true;
        while(running)
        {
            Console.Write("$ ");
            var prompt = Console.ReadLine();

            switch(prompt)
            {
                case "echo":
                    Console.WriteLine(prompt);
                    break;
                case "exit":
                    running = false;
                    break;
                default:
                    Console.WriteLine($"{prompt}: command not found");
                    break;
            }
        }
    }
}
