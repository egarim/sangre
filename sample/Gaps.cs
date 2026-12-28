// C# that Sangre refused before: an initializer after a constructor call, tuples, HashSet,
// and generic methods that are virtual or that an interface asks for.
using System;
using System.Threading;
using System.Collections.Generic;
using System.Linq;

class Point
{
    public int X;
    public int Y;
    public string Tag = "none";
    public Point(int x) { X = x; Y = x * 10; }
}
class Node
{
    public int Value;
    public Node? Next;
    public List<int> Marks = new List<int>();
    public Node(int value) { Value = value; }
}

class Person
{
    public string Name = "";
    public int Age;
    public (int X, int Y) Home;
    public (string, int) Pair() => (Name, Age);
}

class Bag
{
    public HashSet<string> Seen = new HashSet<string>();
    public bool Visit(string s) => Seen.Add(s);
}

interface IPicker
{
    T Pick<T>(T a, T b);
}
abstract class Shape
{
    public string Name = "";
    public abstract T Choose<T>(T small, T big);
    public virtual List<T> Repeat<T>(T item) => new List<T> { item };
    public string Describe<T>(T extra) => $"{Name}:{extra}";
}
class Dot : Shape, IPicker
{
    public override T Choose<T>(T small, T big) => small;
    public T Pick<T>(T a, T b) => a;
}
class Wall : Shape, IPicker
{
    public int Count = 3;
    public override T Choose<T>(T small, T big) => big;
    public override List<T> Repeat<T>(T item)
    {
        var all = new List<T>();
        for (var i = 0; i < Count; i++) all.Add(item);
        return all;
    }
    public T Pick<T>(T a, T b) => Choose(b, a);
}
static class Gaps
{
    static void Initializers()
    {
        var p = new Point(2) { Y = 5, Tag = "set" };
        var q = new Point(3) { Tag = "q" + p.Tag };
        var a = new Node(1);
        var b = new Node(2) { Next = a, Marks = new List<int> { 7, 8 } };
        var c = new Node(3) { Next = new Node(4) { Next = b } };
        a.Next = c;   // a ring: Node is shared
        Console.WriteLine($"{p.X} {p.Y} {p.Tag} {q.Y} {q.Tag} {b.Next!.Value} {b.Marks.Count} {c.Next!.Next!.Marks[1]} {a.Next!.Next!.Value}");
    }

    static (int Min, int Max) Range(List<int> items)
    {
        var min = items[0];
        var max = items[0];
        foreach (var i in items) { if (i < min) min = i; if (i > max) max = i; }
        return (min, max);
    }
    static (string, double, bool) Three(int n) => ("n" + n, n / 2.0, n % 2 == 0);
    static int Dist((int X, int Y) a, (int X, int Y) b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    static (int, int) Moved((int, int) p, int by) { p.Item1 += by; return p; }

    static void Tuples()
    {
        var r = Range(new List<int> { 4, 9, 2, 7 });
        var (lo, hi) = Range(new List<int> { 5, 3 });
        (string label, double half, bool even) = Three(7);
        var t = Three(8);
        Console.WriteLine($"{r.Min} {r.Max} {lo} {hi} {label} {half} {even} {t.Item1} {t.Item2} {t.Item3}");

        var a = 1;
        var b = 2;
        (a, b) = (b, a);
        (int x, int y) p = (3, 4);
        var q = p;
        q.x = 30;
        p.y++;
        var origin = (0, 0);
        var m = Moved(p, 10);
        Console.WriteLine($"{a} {b} {p.x} {p.y} {q.x} {q.y} {Dist(p, q)} {p == (3, 5)} {p != q} {origin == (0, 0)} {m.Item1} {p.x}");

        var people = new List<(string Name, int Age)> { ("Ana", 30), ("Bo", 25) };
        people.Add(("Cy", 41));
        var text = "";
        foreach (var (name, age) in people) text += $"{name}:{age} ";
        foreach (var one in people) text += one.Name.Length;
        var oldest = people.OrderByDescending(x => x.Age).First();
        var grid = new Dictionary<(int, int), string>();
        grid[(1, 2)] = "a";
        grid[(2, 1)] = "b";
        Console.WriteLine($"{grid.Keys.Count(k => k.Item1 > 1)} {string.Join("", grid.Values.OrderByDescending(v => v))}");
        Thread.Sleep(1);
        Console.WriteLine($"{{braces}} around {{{grid.Count}}}");
        Console.WriteLine($"{Math.Sqrt(16)} {Math.Floor(2.7)} {Math.Pow(2, 10)} {(int)(Math.Cos(0) * 10 + (3 + 4) * 0.5)}");
        var who = new Person { Name = "Di", Age = 9, Home = (5, 6) };
        who.Home.X = 50;
        var (n2, _) = who.Pair();
        Console.WriteLine($"{text} {oldest.Name} {people.Count} {grid[(2, 1)]} {grid.ContainsKey((1, 2))} {grid.ContainsKey((9, 9))} {who.Home.X + who.Home.Y} {n2} {people[1].Age}");
    }

    static int Distinct(List<int> items)
    {
        var seen = new HashSet<int>();
        foreach (var i in items) seen.Add(i);
        return seen.Count;
    }
    static void Fill(HashSet<int> into, int upTo) { for (var i = 0; i < upTo; i++) into.Add(i * i % 7); }
    static void Sets()
    {
        var s = new HashSet<string> { "pear", "apple", "pear" };
        var added = s.Add("fig");
        var again = s.Add("apple");
        s.Add("kiwi");
        s.Remove("pear");
        var all = "";
        foreach (var x in s) all += x + " ";
        Console.WriteLine($"{added} {again} {s.Count} {s.Contains("fig")} {s.Contains("pear")} {all}");

        var nums = new HashSet<int>(new List<int> { 3, 1, 3, 2 });
        var other = new HashSet<int> { 2, 9 };
        var copy = new HashSet<int>(nums);
        nums.UnionWith(other);
        copy.IntersectWith(other);
        var left = new HashSet<int>(nums);
        left.ExceptWith(new List<int> { 1, 9, 40 });
        Console.WriteLine($"{string.Join(",", nums)} | {string.Join(",", copy)} | {string.Join(",", left)} {nums.Overlaps(other)} {copy.IsSubsetOf(nums)} {left.SetEquals(new[] { 2, 3 })} {nums.Sum()} {nums.Where(n => n > 2).Count()}");

        var bag = new Bag();
        var firsts = 0;
        foreach (var w in "a b a c b a".Split(' ')) if (bag.Visit(w)) firsts++;
        var squares = new HashSet<int>();
        Fill(squares, 20);
        Console.WriteLine($"{firsts} {bag.Seen.Count} {Distinct(new List<int> { 5, 5, 6 })} {squares.Count} {string.Join(" ", squares.OrderBy(x => x))}");
        squares.Clear();
        Console.WriteLine(squares.Count);
    }

    static string Both(IPicker p) => p.Pick("left", "right") + p.Pick(1, 2);
    static void VirtualGenerics()
    {
        var shapes = new List<Shape> { new Dot { Name = "dot" }, new Wall { Name = "wall" } };
        foreach (var s in shapes)
            Console.WriteLine($"{s.Choose(1, 100)} {s.Choose("s", "b")} {s.Choose(0.5, 2.5)} {s.Repeat("x").Count} {s.Repeat(7).Count} {s.Describe(true)}");
        Console.WriteLine($"{Both(new Dot())} {Both(new Wall())}");
    }

    static void Main()
    {
        Initializers();
        Tuples();
        Sets();
        VirtualGenerics();
    }
}
