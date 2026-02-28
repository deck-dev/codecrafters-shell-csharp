class Program
{
    static void Main()
    {
        while(true)
        {
            Console.Write("$ ");
            var prompt = Console.ReadLine();
            if(prompt == "exit")
                break;
            Console.WriteLine($"{prompt}: command not found");
        }
    }
}
