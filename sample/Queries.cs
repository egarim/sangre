// LINQ as C# has it: Where, Select, Any, All, Count, First, Sum, Max, Min, OrderBy, Take, Skip, Distinct.
// `sangre build sample/Queries.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;
using System.Linq;

class Person
{
    public string Name = "";
    public int Age;
    public string City = "";
    public List<int> Scores = new();

    public bool Adult => Age >= 18;
}

static class Queries
{
    static int Oldest(List<Person> people) => people.Max(p => p.Age);

    static List<string> NamesIn(List<Person> people, string city) =>
        people.Where(p => p.City == city).Select(p => p.Name).ToList();

    static void Main()
    {
        var people = new List<Person>
        {
            new Person { Name = "Ana", Age = 34, City = "Lima", Scores = new List<int> { 7, 9 } },
            new Person { Name = "Beto", Age = 15, City = "Quito", Scores = new List<int> { 4 } },
            new Person { Name = "Carla", Age = 52, City = "Lima", Scores = new List<int>() },
            new Person { Name = "Dario", Age = 27, City = "Bogota", Scores = new List<int> { 10, 10, 8 } },
            new Person { Name = "Eva", Age = 15, City = "Quito", Scores = new List<int> { 6, 5 } },
        };
        int[] numbers = { 5, 3, 8, 3, 1, 8, 9 };

        var adults = people.Where(p => p.Adult).Select(p => p.Name).ToList();
        Console.WriteLine(string.Join(", ", adults));
        Console.WriteLine(string.Join(", ", NamesIn(people, "Quito")));
        Console.WriteLine($"{people.Count(p => p.Age < 18)} minors, oldest is {Oldest(people)}, youngest is {people.Min(p => p.Age)}");
        Console.WriteLine($"any in Lima: {people.Any(p => p.City == "Lima")}, all adults: {people.All(p => p.Adult)}, any at all: {people.Any()}");
        Console.WriteLine($"sum {numbers.Sum()}, even sum {numbers.Where(n => n % 2 == 0).Sum()}, doubled max {numbers.Max(n => n * 2)}");

        foreach (var p in people.OrderBy(p => p.Age)) Console.Write($"{p.Name}({p.Age}) ");
        Console.WriteLine();
        foreach (var p in people.OrderByDescending(p => p.Name).Take(2)) Console.Write($"{p.Name} ");
        Console.WriteLine();
        Console.WriteLine(string.Join(" ", numbers.Distinct().OrderBy(n => n).Select(n => n.ToString())));
        Console.WriteLine(string.Join(" ", numbers.Skip(2).Take(3).Select(n => $"<{n}>")));
        Console.WriteLine(string.Join(", ", people.Select(p => p.City).Distinct().OrderBy(c => c)));

        var first = people.First(p => p.Age > 30).Name;
        var firstBig = numbers.First(n => n > 5);
        string? nobody = people.Select(p => p.Name).FirstOrDefault(n => n.StartsWith("Z"));
        string? somebody = people.Select(p => p.Name).FirstOrDefault(n => n.StartsWith("D"));
        Console.WriteLine($"{first} {firstBig} [{nobody ?? "nobody"}] [{somebody ?? "nobody"}] {numbers.FirstOrDefault(n => n > 100)}");

        // a query inside a query, and one over a list inside an object
        var keen = people.Where(p => p.Scores.Any(s => s >= 9)).Select(p => p.Name).ToList();
        Console.WriteLine(string.Join(", ", keen));
        foreach (var p in people.Where(p => p.Scores.Count > 0)) Console.Write($"{p.Name}:{p.Scores.Sum()} ");
        Console.WriteLine();

        var limit = 20;
        var young = people.Where(p => p.Age < limit).Select(p => p.Name.ToUpper()).ToArray();
        Console.WriteLine($"{young.Length}: {string.Join("+", young)}");

        try
        {
            Console.WriteLine(numbers.First(n => n > 100));
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(e.Message);
        }
        var none = new List<int>();
        try { Console.WriteLine(none.Max()); }
        catch (InvalidOperationException e) { Console.WriteLine(e.Message); }
    }
}
