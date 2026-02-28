class Program
{
    static void Main()
    {
        Console.Write("$ ");
        var prompt = Console.ReadLine();
        Console.WriteLine($"{prompt}: command not found");
    }
}
