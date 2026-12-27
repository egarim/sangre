// A whole program in plain C#. `sangre build sample/Hello.cs` makes a native executable.
using System;

static class Hello
{
    static int[] Sieve(int limit)
    {
        var composite = new bool[limit + 1];
        var count = 0;
        for (int i = 2; i <= limit; i++)
        {
            if (composite[i]) continue;
            count++;
            for (long j = (long)i * i; j <= limit; j += i) composite[j] = true;
        }
        var primes = new int[count];
        var k = 0;
        for (int i = 2; i <= limit; i++)
            if (!composite[i])
            {
                primes[k] = i;
                k++;
            }
        return primes;
    }

    static void Reverse(int[] xs)
    {
        for (int i = 0, j = xs.Length - 1; i < j; i++, j--)
        {
            int t = xs[i];
            xs[i] = xs[j];
            xs[j] = t;
        }
    }

    static string Join(string[] words, string sep)
    {
        string s = "";
        foreach (var w in words)
        {
            if (s != "") s += sep;
            s += w;
        }
        return s;
    }

    static double Average(int[] xs)
    {
        long sum = 0;
        foreach (var x in xs) sum += x;
        return (double)sum / xs.Length;
    }

    static void Report(string title, int[] xs)
    {
        Console.Write(title + ":");
        foreach (var x in xs) Console.Write(" " + x);
        Console.WriteLine();
    }

    static void Main()
    {
        string[] words = { "Hola", "desde", "Sangre" };
        var greeting = Join(words, " ");
        Console.WriteLine(greeting + "!");
        Console.WriteLine($"{greeting.Length} characters, {words.Length} words, \"quoted\" and $5");

        var primes = Sieve(60);
        Report("primes", primes);
        Reverse(primes);
        Report("reversed", primes);
        Console.WriteLine($"average {Average(primes)}, whole {Average(new[] { 2, 4 })}, any above 50: {primes[0] > 50}");

        // .NET library calls that Sangre bridges to Blood.
        string padded = "  native, por favor  ";
        string clean = padded.Trim().Replace("por favor", "please");
        Console.WriteLine($"[{clean}] starts with native: {clean.StartsWith("native")}, has comma: {clean.Contains(",")}");
        Console.WriteLine($"max {Math.Max(primes[0], 100)}, min {Math.Min(3.5, 2)}, abs {Math.Abs(-42)} and {Math.Abs(-2.5)}");

        var big = Sieve(2_000_000);
        Console.WriteLine($"{big.Length} primes below 2,000,000; the last is {big[big.Length - 1]}");
    }
}
