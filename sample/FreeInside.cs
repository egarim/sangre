// Shared objects are freed inside the loops of any method, not only in Main: five million objects, two megabytes.
// While a method runs, everything older than its start is kept: its callers may still hold it.
using System;
using System.Collections.Generic;

class Node
{
    public int Value;
    public Node? Next;
    public List<Node> Kids = new List<Node>();
    public Node(int value) { Value = value; }
}

class Pool
{
    public List<Node> Kept = new List<Node>();
    public Dictionary<Node, string> Names = new Dictionary<Node, string>();
    public Node? Last;

    // a long loop inside a method of a (plain) class
    public int Churn(int rounds)
    {
        var seen = 0;
        for (var i = 0; i < rounds; i++)
        {
            var n = new Node(i);
            n.Kids.Add(new Node(i + 1));
            n.Next = Last;
            if (i % 100000 == 0) { Kept.Add(n); Names[n] = $"n{i}"; }
            Last = i % 3 == 0 ? null : n;
            seen += n.Kids[0].Value - i;
        }
        return seen;
    }
}

static class FreeInside
{
    static List<Node> Fresh(int n)
    {
        var all = new List<Node>();
        for (var i = 0; i < n; i++) all.Add(new Node(i));
        return all;
    }

    // the caller holds `outer` and `mine` while this runs and frees
    static int Work(Node outer, int rounds)
    {
        var total = 0;
        Node? prev = null;
        var r = 0;
        while (r < rounds)
        {
            var made = new Node(r);
            made.Next = prev;
            prev = r % 1000 == 0 ? null : r % 5 == 0 ? made : prev;
            outer.Value++;
            total += made.Next == null ? 0 : 1;
            r++;
        }
        // a loop over the result of a call, freeing inside it
        foreach (var f in Fresh(5))
            for (var k = 0; k < 400000; k++) { var t = new Node(k); t.Next = f; total += t.Next!.Value; }
        return total;
    }

    static void Main()
    {
        var pool = new Pool();
        var a = pool.Churn(1000000);
        var outer = new Node(0);
        var mine = new Node(7);
        mine.Next = new Node(8);
        outer.Kids.Add(mine);
        var b = Work(outer, 1000000);
        var depth = 0;
        var names = "";
        foreach (var k in pool.Kept) { depth += k.Kids.Count; names += pool.Names[k] + " "; }
        Console.WriteLine($"{a} {b} {outer.Value} {mine.Next!.Value} {outer.Kids[0].Value} {pool.Kept.Count} {depth} {names}{pool.Names.Count}");
    }
}
