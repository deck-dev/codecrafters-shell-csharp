class Program
{
    static void Main()
    {
        while(true)
        {
            Console.Write("$ ");
            var prompt = Console.ReadLine();
            Console.WriteLine($"{prompt}: command not found");
            Environment.Exit(1);
        }
    }
}
