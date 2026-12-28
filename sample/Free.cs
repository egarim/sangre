// Shared objects are freed: this makes over three million of them and keeps about a hundred.
// `sangre build sample/Free.cs`; the program stays at a couple of megabytes.
using System;
using System.Collections.Generic;

abstract class Item
{
    public string Name = "";
    public Item? Before;
    public abstract int Weight();
}
class Light : Item { public override int Weight() => 1; }
class Heavy : Item
{
    public List<Item> Inside = new List<Item>();
    public override int Weight()
    {
        var sum = 5;
        foreach (var i in Inside) sum += i.Weight();
        return sum;
    }
}
class Node
{
    public int Value;
    public Node? Next;
    public Node(int value) { Value = value; }
}
class Shelf
{
    public Dictionary<string, Node> ByName = new Dictionary<string, Node>();
    public Node? Top;
}

static class Free
{
    static Node Chain(int n)
    {
        var head = new Node(0);
        var cur = head;
        for (var i = 1; i < n; i++)
        {
            var next = new Node(i);
            cur.Next = next;
            cur = next;
        }
        return head;
    }

    static int Length(Node? at)
    {
        var n = 0;
        var cur = at;
        while (cur != null) { n++; cur = cur.Next; }
        return n;
    }

    static void Main()
    {
        var kept = new List<Node>();
        var shelf = new Shelf();
        Node? last = null;
        long total = 0;
        Item? chain = null;
        var heavy = new Heavy { Name = "box" };
        for (var round = 0; round < 300000; round++)
        {
            var list = Chain(10);              // ten objects, garbage after this round
            total += Length(list);
            if (round % 50000 == 0)
            {
                kept.Add(list);               // these stay
                shelf.ByName[$"r{round}"] = list.Next!;
                shelf.Top = list;
            }
            last = list.Next;
            Item made = round % 2 == 0 ? new Light { Name = "l" } : new Heavy { Name = "h" };
            made.Before = round % 1000 == 0 ? null : chain;
            chain = round % 7 == 0 ? made : chain;
            if (round % 100000 == 0) heavy.Inside.Add(made);
        }
        var sum = 0;
        foreach (var k in kept) sum += Length(k) + k.Value;
        var deep = 0;
        var at = chain;
        while (at != null) { deep++; at = at.Before; }
        Console.WriteLine($"{total} {sum} {Length(last)} {shelf.ByName.Count} {Length(shelf.ByName["r50000"])} {Length(shelf.Top)} {deep} {heavy.Weight()} {chain!.Name}");
    }
}
