// Smaller pieces of C#: switch expressions and patterns, StringBuilder, lambdas in variables.
// `sangre build sample/More.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;
using System.Text;

enum Level { Low, Mid, High }

class Report
{
    public StringBuilder Text = new StringBuilder();
    public int Lines;

    public void Add(string line)
    {
        Text.Append(Lines + 1).Append(". ").AppendLine(line);
        Lines++;
    }
}

static class More
{
    static string Grade(int score) => score switch
    {
        < 0 or > 100 => "invalid",
        >= 90 => "A",
        >= 75 and < 90 => "B",
        50 => "exactly half",
        _ => "C",
    };

    static string Name(Level level, bool loud) => level switch
    {
        Level.Low => "low",
        Level.Mid when loud => "MID",
        Level.Mid => "mid",
        _ => loud ? "HIGH" : "high",
    };

    static int Weight(string kind)
    {
        switch (kind)
        {
            case "feather" or "leaf": return 1;
            case "brick": return 20;
            default: return 5;
        }
    }

    static void Fill(StringBuilder sb, int count)
    {
        for (int i = 0; i < count; i++) sb.Append('*');
    }

    static void Main()
    {
        foreach (var score in new[] { 95, 80, 50, 10, 120 }) Console.Write(Grade(score) + " ");
        Console.WriteLine();
        Console.WriteLine($"{Name(Level.Low, true)} {Name(Level.Mid, true)} {Name(Level.Mid, false)} {Name(Level.High, true)}");
        var top = Level.High;
        Console.WriteLine($"{top} beats {Level.Low}; " + top);
        Console.WriteLine($"{Weight("leaf")} {Weight("brick")} {Weight("chair")}");

        var n = 7;
        Console.WriteLine($"{n is > 5 and < 10} {n is 1 or 2} {n is not 7}");
        var size = n switch { 1 => "one", 7 => "seven", _ => "many" };
        Console.WriteLine(size);

        var sb = new StringBuilder("start");
        sb.Append(": ").Append(42).Append(' ').Append(true).AppendLine();
        sb.AppendLine("second line");
        Fill(sb, 5);
        Console.WriteLine(sb.ToString());
        Console.WriteLine(sb.Length);
        sb.Clear();
        sb.Append("empty again");
        Console.WriteLine(sb);

        var report = new Report();
        report.Add("first");
        report.Add("second");
        Console.Write(report.Text.ToString());
        Console.WriteLine(report.Lines);

        Func<int, int> twice = x => x * 2;
        Func<int, int, int> larger = (a, b) => a > b ? a : b;
        Func<string, string> shout = s => s.ToUpper() + "!";
        var bonus = 3;
        Func<int, int> plusBonus = x => x + bonus;
        Action<string> say = m => Console.WriteLine("> " + m);
        Console.WriteLine($"{twice(21)} {larger(3, 9)} {shout("hey")} {plusBonus(4)} {twice(larger(n, 2))}");
        bonus = 10;
        Console.WriteLine(plusBonus(4));
        say("done");
    }
}
