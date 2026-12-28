// Generic classes and generic methods of your own, and more of Dictionary.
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

// generic methods inside a generic class, and inside classes with a base class
class Bag<T>
{
    public List<T> Items = new List<T>();
    public void Add(T item) => Items.Add(item);
    public string With<TOther>(TOther other) => $"{Items.Count} and {other}";
    public Bag<TOther> Same<TOther>(TOther filler)
    {
        var made = new Bag<TOther>();
        foreach (var item in Items) made.Add(filler);
        return made;
    }
}

abstract class Animal
{
    public string Name = "";
    public abstract string Sound();
    public string Tell<T>(T extra) => $"{Name} says {Sound()} {extra}";
}
class Dog : Animal
{
    public override string Sound() => "guau";
    public List<T> Fetch<T>(T thing, int times)
    {
        var all = new List<T>();
        for (var i = 0; i < times; i++) all.Add(thing);
        return all;
    }
}

static class Generics
{
    static void InClasses()
    {
        var ints = new Bag<int>();
        ints.Add(1); ints.Add(2);
        var words = new Bag<string>();
        words.Add("a");
        Console.WriteLine($"{ints.With("x")} | {ints.With(2.5)} | {words.With(7)} | {ints.Same("z").Items[1]} | {words.Same(3).With(true)}");
        var dog = new Dog { Name = "Fido" };
        Animal pet = dog;
        Console.WriteLine($"{pet.Tell(3)} | {pet.Tell("ok")} | {dog.Fetch("stick", 3).Count} | {dog.Fetch(1.5, 2)[0]}");
    }

    // generic methods: one native function for each type they are used with
    static T Last<T>(List<T> items) => items[items.Count - 1];

    static void Swap<T>(ref T a, ref T b)
    {
        var keep = a;
        a = b;
        b = keep;
    }

    static T Largest<T>(List<T> items) where T : IComparable<T>
    {
        var best = items[0];
        foreach (var item in items)
            if (item.CompareTo(best) > 0) best = item;
        return best;
    }

    static List<T> Repeat<T>(T item, int times)
    {
        var all = new List<T>();
        for (var i = 0; i < times; i++) all.Add(item);
        return all;
    }

    static string Describe<T>(string what, T value) => $"{what}: {value}";

    static Box<T> Wrap<T>(T value) => new Box<T>(value);

    static string Both<TA, TB>(TA a, TB b) => Describe("first", a) + ", " + Describe("second", b);

    static void Methods()
    {
        var numbers = new List<int> { 3, 9, 4 };
        var words = new List<string> { "pera", "uva", "manzana" };
        Console.WriteLine($"{Last(numbers)} {Last(words)} {Largest(numbers)} {Largest(words)}");
        var x = 1;
        var y = 2;
        Swap(ref x, ref y);
        var left = "left";
        var right = "right";
        Swap(ref left, ref right);
        Console.WriteLine($"{x} {y} {left} {right}");
        Console.WriteLine($"{Repeat("ab", 3).Count} {Repeat(1.5, 2)[1]} {Describe("pi", 3.5)} {Describe("ok", true)}");
        var wrapped = Wrap(7);
        var word = Wrap("siete");
        Console.WriteLine($"{wrapped.Get() + 1} {word.Get()} {Both(1, "uno")} {Both("dos", 2.5)}");
    }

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
        Methods();
        InClasses();
    }
}
