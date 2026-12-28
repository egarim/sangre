// Exceptions as C# has them: throw, try, catch by type, finally, rethrow, and a message when nobody catches.
// `sangre build sample/Exceptions.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;
using System.IO;

class TooHeavy : InvalidOperationException
{
    public TooHeavy(string message) : base(message) { }
}

static class Exceptions
{
    static int Half(int n)
    {
        if (n % 2 != 0) throw new ArgumentException($"{n} is odd");
        return n / 2;
    }

    static int Load(int kilos)
    {
        if (kilos > 100) throw new TooHeavy($"{kilos} kg is too heavy");
        if (kilos < 0) throw new ArgumentOutOfRangeException("kilos must not be negative");
        return kilos;
    }

    // An exception passes through methods that do not catch it.
    static int Quarter(int n) => Half(Half(n));

    static string Describe(int kilos)
    {
        try
        {
            return $"loaded {Load(kilos)}";
        }
        catch (TooHeavy e)
        {
            return "refused: " + e.Message;
        }
        catch (ArgumentException e) when (kilos < -10)
        {
            return "far below zero: " + e.Message;
        }
        catch (ArgumentException)
        {
            return "bad argument";
        }
    }

    static int Total(List<string> texts)
    {
        var total = 0;
        foreach (var text in texts)
        {
            try
            {
                total += int.Parse(text);
            }
            catch (FormatException e)
            {
                Console.WriteLine($"skipped: {e.Message}");
            }
        }
        return total;
    }

    static void Steps(int n)
    {
        var log = new List<string>();
        try
        {
            log.Add("start");
            log.Add($"quarter {Quarter(n)}");
        }
        catch (ArgumentException)
        {
            log.Add("caught, thrown again");
            throw;
        }
        finally
        {
            log.Add("finally");
            Console.WriteLine(string.Join(", ", log));
        }
    }

    static void Main()
    {
        Console.WriteLine(Quarter(12));
        try
        {
            Console.WriteLine(Quarter(6));
            Console.WriteLine("not reached");
        }
        catch (Exception e)
        {
            Console.WriteLine($"caught: {e.Message}");
        }

        Console.WriteLine(Describe(40));
        Console.WriteLine(Describe(400));
        Console.WriteLine(Describe(-1));
        Console.WriteLine(Describe(-50));
        Console.WriteLine(Total(new List<string> { "4", "four", " 38 " }));

        Steps(8);
        try { Steps(10); }
        catch (InvalidOperationException) { Console.WriteLine("wrong catch"); }
        catch (Exception e) { Console.WriteLine($"outside: {e.Message}"); }

        try
        {
            var text = File.ReadAllText("out/no-such-file.txt");
            Console.WriteLine(text.Length);
        }
        catch (IOException)
        {
            Console.WriteLine("no such file");
        }

        try
        {
            try { throw new InvalidOperationException("inner"); }
            finally { Console.WriteLine("cleanup"); }
        }
        catch (Exception e)
        {
            Console.WriteLine($"after cleanup: {e.Message}");
        }

        Console.WriteLine(int.Parse("12x"));
    }
}
