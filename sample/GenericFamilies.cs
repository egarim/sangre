// Generic classes with a base class or an interface: each use (ListStack<int>, ListStack<string>) is a class of its own
// in the family, with its own virtual methods. Also generic methods that are virtual.
using System;
using System.Collections.Generic;

interface IStack<T>
{
    void Push(T item);
    T Pop();
    int Count { get; }
}
class ListStack<T> : IStack<T>
{
    protected List<T> items = new List<T>();
    public int Count { get; set; }
    public virtual void Push(T item) { items.Add(item); Count++; }
    public T Pop() { var last = items[items.Count - 1]; items.RemoveAt(items.Count - 1); Count--; return last; }
}
class LoudStack<T> : ListStack<T>
{
    public int Pushes;
    public override void Push(T item) { Pushes++; base.Push(item); }
}
abstract class Shape
{
    public abstract double Area();
}
class Tagged<T> : Shape
{
    public T Tag;
    public double Size;
    public Tagged(T tag, double size) { Tag = tag; Size = size; }
    public override double Area() => Size * Size;
}
class Words : ListStack<string>
{
    public string Joined() => string.Join("+", items);
}
abstract class Holder<V>
{
    public V Value;
    public Holder<V>? Next;
    protected Holder(V value) { Value = value; }
    public abstract string Show();
    public virtual TOut Map<TOut>(Func<V, TOut> f) => f(Value);
    public int Length() { var n = 0; for (Holder<V>? at = this; at != null; at = at.Next) n++; return n; }
}
class Keyed<K, V> : Holder<V>
{
    public K Key;
    public Keyed(K key, V value) : base(value) { Key = key; }
    public override string Show() => $"{Key}={Value}";
}
class Plain<V> : Holder<V>
{
    public Plain(V value) : base(value) { }
    public override string Show() => $"[{Value}]";
    public override TOut Map<TOut>(Func<V, TOut> f) => f(Value);
}
interface INamed { string Name(); }
class Named<T> : INamed
{
    public T What;
    public Named(T what) { What = what; }
    public string Name() => "named " + What;
}
class Fixed : INamed { public string Name() => "fixed"; }
static class GenericFamilies
{
    static int Fill(IStack<int> s) { for (var i = 1; i <= 3; i++) s.Push(i * i); return s.Pop() + s.Count; }
    static void Stacks()
    {
        var plain = new ListStack<int>();
        var loud = new LoudStack<int>();
        Console.WriteLine($"{Fill(plain)} {Fill(loud)} {loud.Pushes}");
        IStack<string> names = new LoudStack<string>();
        names.Push("a"); names.Push("b");
        var w = new Words();
        w.Push("x"); w.Push("y");
        var shapes = new List<Shape> { new Tagged<int>(7, 2), new Tagged<string>("s", 3) };
        var total = 0.0;
        foreach (var s in shapes) total += s.Area();
        Console.WriteLine($"{names.Pop()} {names.Count} {w.Joined()} {w.Count} {total} {shapes[0] is Tagged<int>} {shapes[1] is Tagged<int>}");
    }
    static string All<V>(Holder<V> first)
    {
        var text = "";
        for (Holder<V>? at = first; at != null; at = at.Next) text += at.Show() + " ";
        return text;
    }
    static void Chains()
    {
        Holder<int> a = new Keyed<string, int>("k", 1);
        Holder<int> b = new Plain<int>(2);
        var c = new Keyed<double, int>(0.5, 3);
        a.Next = b; b.Next = c;
        b.Value += 40;
        Holder<string> s = new Plain<string>("only");
        Console.WriteLine($"{All(a)}| {All(s)}| {a.Length()} {c.Length()} {a.Map(v => v * 2)} {b.Map(v => "v" + v)} {s.Map(v => v.Length)}");
        var names = new List<INamed> { new Named<int>(4), new Fixed(), new Named<string>("x") };
        foreach (var n in names) Console.Write(n.Name() + (n is Named<int> ? "! " : " "));
        Console.WriteLine(c.Key);
    }

    static void Main()
    {
        Stacks();
        Chains();
    }
}
