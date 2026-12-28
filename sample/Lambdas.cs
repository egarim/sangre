// Lambdas and methods kept as values: in variables, fields, lists, dictionaries, handed to methods and returned.
// A lambda and the method it was made in share the variables it uses, as in C#.
using System;
using System.Collections.Generic;

delegate int Combine(int a, int b);

class Counter
{
    public int Count;
    public string Name = "";
    public Func<int, int> Step = x => x + 1;
    public Action Bump() => () => Count++;
    public Func<int, string> Labeler(string prefix) => n => $"{prefix}{Name}{n + Count}";
    int Twice(int x) => x * 2 + Count;
    public Func<int, int> Doubler() => Twice;
}

class Button
{
    public string Text = "";
    public Action<string>? Clicked;
    public void Click() { if (Clicked != null) Clicked(Text); }
}

static class Lambdas
{
    static int Apply(Func<int, int> f, int x) => f(f(x));
    static List<TOut> Map<TIn, TOut>(List<TIn> items, Func<TIn, TOut> f)
    {
        var all = new List<TOut>();
        foreach (var item in items) all.Add(f(item));
        return all;
    }
    static Func<int, int> Adder(int by) => x => x + by;
    static Func<int, int> Compose(Func<int, int> f, Func<int, int> g) => x => g(f(x));
    static int Square(int x) => x * x;
    static bool Check(Predicate<string> test, string s) => test(s);
    static void Each(List<int> items, Action<int> act) { foreach (var i in items) act(i); }
    static int Parse(Func<string, int> f, string s)
    {
        try { return f(s); }
        catch (FormatException) { return -1; }
    }

    static void Values()
    {
        var add5 = Adder(5);
        Func<int, int> sq = Square;
        var both = Compose(add5, sq);
        Console.WriteLine($"{Apply(add5, 1)} {Apply(sq, 3)} {both(2)} {Apply(x => x - 1, 10)}");

        var ops = new Dictionary<string, Combine>();
        ops["+"] = (a, b) => a + b;
        ops["*"] = (a, b) => a * b;
        Combine minus = delegate (int a, int b) { return a - b; };
        ops["-"] = minus;
        Console.WriteLine($"{ops["+"](3, 4)} {ops["*"](3, 4)} {ops["-"](3, 4)}");

        var steps = new List<Func<int, int>> { add5, sq, x => { var y = x * 10; return y + 1; } };
        var v = 1;
        var trace = "";
        foreach (var step in steps) { v = step(v); trace += v + " "; }
        Console.WriteLine(trace);

        var words = Map(new List<int> { 1, 2, 3 }, n => "w" + n * 11);
        var lens = Map(words, w => w.Length * 2);
        Console.WriteLine($"{string.Join(",", words)} {lens[2]} {Check(s => s.StartsWith("a"), "abc")} {Check(s => s.Length > 5, "abc")}");

        var c = new Counter { Name = "c" };
        var bump = c.Bump();
        bump(); bump(); bump();
        var label = c.Labeler("#");
        c.Count += 10;
        Console.WriteLine($"{c.Count} {label(1)} {c.Step(4)} {c.Doubler()(5)}");
        c.Step = x => x * 100;
        Console.WriteLine(c.Step(4));

        var log = new List<string>();
        Action<string> say = s => Console.WriteLine("said " + s);
        var button = new Button { Text = "ok" };
        button.Click();
        button.Clicked = say;
        button.Click();
        var total = new Counter();
        Each(new List<int> { 1, 2, 3 }, i => total.Count += i);
        Each(new List<int> { 4, 5 }, i => Console.Write(i + ";"));
        Console.WriteLine($" {total.Count} {Parse(s => int.Parse(s), "12")} {Parse(s => int.Parse(s) * 2, "x")}");
    }
    static Func<int> Numbers()
    {
        var n = 0;
        return () => { n++; return n; };
    }
    static void Captured()
    {
        var sum = 0;
        var names = "";
        Each(new List<int> { 1, 2, 3 }, x => sum += x);
        Each(new List<int> { 4, 5 }, x => { sum += x; names += x + ","; });
        var a = Numbers();
        var b = Numbers();
        var limit = 10;
        Func<int, bool> under = x => x < limit;
        limit = 3;                                  // the lambda sees the new value
        var acts = new List<Action>();
        var log = "";
        for (var i = 0; i < 3; i++) acts.Add(() => log += i);      // one i for all: 333
        foreach (var w in new List<string> { "a", "b" }) acts.Add(() => log += w);
        foreach (var act in acts) act();
        Console.WriteLine($"{sum} {names} {a()} {a()} {a()} {b()} {under(5)} {under(2)} {log}");
        double best = 0.5;
        string? found = null;
        Each(new List<int> { 7, 9, 8 }, x => { if (x > best) { best = x; found = "n" + x; } });
        Console.WriteLine($"{best} {found}");
    }

    static void Main()
    {
        Values();
        Captured();
    }
}
