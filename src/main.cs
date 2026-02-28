class Program
{
    static void Main()
    {
        Console.Write("$ ");
        var prompt = Console.Read();
        Console.WriteLine($"{prompt}: command not found");
    }
}
