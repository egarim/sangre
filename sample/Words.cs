// Dictionary<K, V> and files in plain C#: writes a text file, reads it back and counts its words.
// `sangre build sample/Words.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;
using System.IO;

class Stock
{
    public Dictionary<string, int> Units = new Dictionary<string, int>();

    public void Receive(string product, int units)
    {
        if (Units.ContainsKey(product)) Units[product] += units;
        else Units.Add(product, units);
    }

    public int Total()
    {
        var total = 0;
        foreach (var units in Units.Values) total += units;
        return total;
    }
}

static class Words
{
    static Dictionary<string, int> Count(string[] lines)
    {
        var counts = new Dictionary<string, int>();
        foreach (var line in lines)
        {
            foreach (var word in line.Split(' '))
            {
                if (word == "") continue;
                if (!counts.ContainsKey(word)) counts[word] = 0;
                counts[word]++;
            }
        }
        return counts;
    }

    static void Main()
    {
        var path = "out/words-sample.txt";
        File.WriteAllText(path, "la sangre es roja\nla sangre corre\n");
        File.AppendAllText(path, "roja es la luna\n");
        Console.WriteLine($"file exists: {File.Exists(path)}, other exists: {File.Exists("out/no-such-file.txt")}");

        var text = File.ReadAllText(path);
        var lines = File.ReadAllLines(path);
        Console.WriteLine($"{text.Length} characters, {lines.Length} lines, the second starts with {lines[1].Substring(0, 9)}");

        var counts = Count(lines);
        Console.WriteLine($"{counts.Count} different words, la: {counts["la"]}, sangre: {counts["sangre"]}, luna: {counts["luna"]}");
        foreach (var pair in counts) Console.Write($"{pair.Key}={pair.Value} ");
        Console.WriteLine();

        Console.WriteLine($"removed corre: {counts.Remove("corre")}, again: {counts.Remove("corre")}, has corre: {counts.ContainsKey("corre")}");
        Console.Write("keys:");
        foreach (var key in counts.Keys) Console.Write($" {key}");
        Console.WriteLine();

        var stock = new Stock();
        stock.Receive("pan", 12);
        stock.Receive("vino", int.Parse(" 30 "));
        stock.Receive("pan", 8);
        Console.WriteLine($"pan {stock.Units["pan"]}, vino {stock.Units["vino"]}, total {stock.Total()}, as text {stock.Total().ToString() + "!"}");

        File.Delete(path);
        Console.WriteLine($"after Delete: {File.Exists(path)}");
    }
}
