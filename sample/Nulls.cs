// null as C# has it: `string?`, `int?` and `Customer?` can be null; tests, `??`, `?.` and `??=` work on them.
// `sangre build sample/Nulls.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

class Customer
{
    public string Name = "";
    public string? Nickname;
    public int? Age;
    public int Points;
}

class Order
{
    public int Number;
    public Customer? Buyer;
    public string? Note = null;
}

static class Nulls
{
    static string? Find(List<string> names, string start)
    {
        foreach (var name in names)
            if (name.StartsWith(start)) return name;
        return null;
    }

    static int? Position(List<string> names, string wanted)
    {
        for (int i = 0; i < names.Count; i++)
            if (names[i] == wanted) return i;
        return null;
    }

    static string Greeting(Customer c) => $"Hello {c.Nickname ?? c.Name}";

    static string Describe(Order order)
    {
        if (order.Buyer == null) return $"order {order.Number}: nobody";
        return $"order {order.Number}: {order.Buyer.Name}, {order.Buyer.Points} points, note '{order.Note}'";
    }

    static int Length(string? text) => text?.Length ?? -1;

    static void Main()
    {
        var names = new List<string> { "Ana", "Berta", "Carlos" };
        string? found = Find(names, "Be");
        Console.WriteLine(found != null ? $"found {found}" : "nothing");
        Console.WriteLine(Find(names, "Z") ?? "nobody starts with Z");
        var none = Find(names, "Q");
        if (none is null) Console.WriteLine("none is null");
        none ??= "filled in";
        Console.WriteLine(none);

        int? at = Position(names, "Carlos");
        Console.WriteLine(at.HasValue ? $"at {at.Value}" : "missing");
        Console.WriteLine(Position(names, "Dora") ?? -1);
        int? age = null;
        Console.WriteLine($"age is [{age}]");
        age = 30;
        Console.WriteLine($"age is [{age}], next year {age.Value + 1}, same as 30: {age == 30}");

        var ana = new Customer { Name = "Ana" };
        Console.WriteLine(Greeting(ana));
        ana.Nickname = "Anita";
        ana.Age = 41;
        Console.WriteLine($"{Greeting(ana)} ({ana.Age})");
        ana.Nickname = null;
        Console.WriteLine($"{Greeting(ana)}, nickname length {Length(ana.Nickname)}, name length {Length(ana.Name)}");

        var order = new Order { Number = 7 };
        Console.WriteLine(Describe(order));
        order.Buyer = new Customer { Name = "Berta", Points = 5 };
        order.Buyer.Points += 10;
        order.Buyer.Points++;
        order.Note = "fragile";
        Console.WriteLine(Describe(order));
        Console.WriteLine(order.Buyer?.Nickname ?? "no nickname");
        order.Buyer = null;
        Console.WriteLine(order.Buyer?.Name ?? "no buyer");
        Console.WriteLine(order.Buyer is not null);
    }
}
