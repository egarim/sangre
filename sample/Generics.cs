// Generic classes of your own, and more of Dictionary.
// `sangre build sample/Generics.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

class Box<T>
{
    public T Value;
    public int Reads;

    public Box(T value) { Value = value; }

    public T Get()
    {
        Reads++;
        return Value;
    }

    public void Set(T value) { Value = value; }
}

class Pair<TKey, TValue>
{
    public TKey Key;
    public TValue Value;

    public Pair(TKey key, TValue value)
    {
        Key = key;
        Value = value;
    }

    public string Describe() => $"{Key} -> {Value}";
}

class Stack<T>
{
    public List<T> Items = new List<T>();

    public int Count => Items.Count;

    public void Push(T item) { Items.Add(item); }

    public T Pop()
    {
        if (Items.Count == 0) throw new InvalidOperationException("the stack is empty");
        var top = Items[Items.Count - 1];
        Items.RemoveAt(Items.Count - 1);
        return top;
    }

    public Box<T> Boxed() => new Box<T>(Items[Items.Count - 1]);
}

static class Generics
{
    static void Main()
    {
        var number = new Box<int>(41);
        number.Set(number.Get() + 1);
        var word = new Box<string>("hola");
        word.Set(word.Get() + "!");
        Console.WriteLine($"{number.Get()} {word.Get()} {number.Reads} {word.Reads}");

        var pair = new Pair<string, int>("age", 34);
        var other = new Pair<int, bool>(7, true);
        Console.WriteLine($"{pair.Describe()}, {other.Describe()}");

        var stack = new Stack<string>();
        stack.Push("a");
        stack.Push("b");
        stack.Push("c");
        var boxed = stack.Boxed();
        Console.WriteLine($"{stack.Pop()} {stack.Pop()} {stack.Count} {boxed.Get()}");
        var numbers = new Stack<double>();
        numbers.Push(1.5);
        numbers.Push(2.5);
        Console.WriteLine(numbers.Pop() + numbers.Pop());
        try { numbers.Pop(); }
        catch (InvalidOperationException e) { Console.WriteLine(e.Message); }

        var ages = new Dictionary<string, int> { ["ana"] = 34, ["beto"] = 15 };
        var names = new Dictionary<int, string> { { 1, "one" }, { 2, "two" } };
        if (ages.TryGetValue("ana", out var age)) Console.WriteLine($"ana is {age}");
        if (!ages.TryGetValue("zoe", out var missing)) Console.WriteLine($"no zoe ({missing})");
        if (names.TryGetValue(2, out var two)) Console.WriteLine(two);
        Console.WriteLine($"{ages.GetValueOrDefault("beto")} {ages.GetValueOrDefault("zoe")} {ages.GetValueOrDefault("zoe", -1)} {names.GetValueOrDefault(9, "none")}");
        Console.WriteLine($"{ages.TryAdd("carla", 52)} {ages.TryAdd("ana", 1)} {ages["ana"]} {ages.Count} {ages.ContainsValue(52)} {ages.ContainsValue(99)}");
        ages["ana"] += 1;
        foreach (var entry in ages) Console.Write($"{entry.Key}={entry.Value} ");
        Console.WriteLine();
    }
}
