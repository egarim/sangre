static class SangreApp
{
    static int Square(int n) => n * n;

    static void Main()
    {
        for (int i = 1; i <= 5; i++) Console.WriteLine($"{i} squared is {Square(i)}");
    }
}
