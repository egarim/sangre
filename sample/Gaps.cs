// C# that Sangre refused before: an initializer after a constructor call, ...
using System;
using System.Collections.Generic;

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

    static void Main()
    {
        Initializers();
    }
}
