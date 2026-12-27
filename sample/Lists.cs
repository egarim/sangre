// List<T> in plain C#. `sangre build sample/Lists.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

struct Basket
{
    public string Owner;
    public List<string> Items;
}

static class Lists
{
    static List<int> Evens(int upTo)
    {
        var found = new List<int>();
        for (int i = 0; i <= upTo; i += 2) found.Add(i);
        return found;
    }

    static int Sum(List<int> xs)
    {
        var total = 0;
        foreach (var x in xs) total += x;
        return total;
    }

    static void Fill(List<string> names, string prefix, int count)
    {
        for (int i = 1; i <= count; i++) names.Add($"{prefix}{i}");
    }

    static void Main()
    {
        var evens = Evens(10);
        Console.WriteLine($"{evens.Count} evens, sum {Sum(evens)}, has 4: {evens.Contains(4)}, has 5: {evens.Contains(5)}");

        evens.RemoveAt(0);
        evens.Insert(1, 99);
        evens[2] = evens[2] * 10;
        Console.WriteLine($"where is 99: {evens.IndexOf(99)}, where is 7: {evens.IndexOf(7)}, removed 8: {evens.Remove(8)}, again: {evens.Remove(8)}");
        evens.Sort();
        evens.Reverse();
        Console.Write("sorted down:");
        foreach (var e in evens) Console.Write($" {e}");
        Console.WriteLine();

        var names = new List<string> { "ana", "luis" };
        Fill(names, "guest", 3);
        var first = names[0];
        names[0] = "ANA";
        Console.WriteLine($"{names.Count} names, first was {first}, now {names[0]}, last {names[names.Count - 1]}, has luis: {names.Contains("luis")}");

        var basket = new Basket { Owner = "Joche", Items = new List<string>() };
        basket.Items.Add("pan");
        basket.Items.Add("vino");
        Console.WriteLine($"{basket.Owner} has {basket.Items.Count} items, the second is {basket.Items[1]}");

        names.Clear();
        Console.WriteLine($"after Clear: {names.Count}");
    }
}
