// Shared objects: one object in two lists, in a list and a field, under two names.
// `sangre build sample/Shared.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

class Person
{
    public string Name;
    public int Age;
    public List<Person> Friends = new List<Person>();
    public Person? Boss;
    public List<string> Notes = new List<string>();

    public Person(string name, int age)
    {
        Name = name;
        Age = age;
    }

    public string Label => $"{Name} ({Age})";

    public void Birthday() { Age++; }

    public void Befriend(Person other)
    {
        Friends.Add(other);
        other.Friends.Add(this);
    }

    public int OldestFriendAge()
    {
        var oldest = 0;
        foreach (var f in Friends)
            if (f.Age > oldest) oldest = f.Age;
        return oldest;
    }
}

class Team
{
    public string Name = "";
    public List<Person> Members = new List<Person>();
    public Person? Lead;
}

class Node
{
    public int Value;
    public Node? Next;
    public Node(int value) { Value = value; }
}

class Tree
{
    public string Name = "";
    public Tree? Left;
    public Tree? Right;
    public Tree? Parent;

    public int Count()
    {
        var n = 1;
        if (Left != null) n += Left.Count();
        if (Right != null) n += Right.Count();
        return n;
    }
}

class Cell<T>
{
    public T Value;
    public Cell<T>? Next;
    public Cell(T value) { Value = value; }
}

class Account
{
    public string Owner = "";
    public double Balance;
    public void Deposit(double amount)
    {
        if (amount <= 0) throw new ArgumentException("amount must be positive");
        Balance += amount;
    }
}

interface INamed { string Name { get; } }

abstract class Shape : INamed
{
    public string Name { get; set; } = "";
    public Shape? Parent;
    public int Hits;
    public abstract double Area();
    public virtual string Describe() => $"{Name} {Area()}";
    public void Hit() { Hits++; if (Parent != null) Parent.Hit(); }
}

class Circle : Shape
{
    public double Radius;
    public Circle(string name, double radius) { Name = name; Radius = radius; }
    public override double Area() => 3 * Radius * Radius;
}

class Square : Shape
{
    public double Side;
    public Square(string name, double side) { Name = name; Side = side; }
    public override double Area() => Side * Side;
    public override string Describe() => "square " + base.Describe();
}

class Group : Shape
{
    public List<Shape> Parts = new List<Shape>();
    public Group(string name) { Name = name; }
    public void Add(Shape s) { Parts.Add(s); s.Parent = this; }
    public override double Area()
    {
        var sum = 0.0;
        foreach (var p in Parts) sum += p.Area();
        return sum;
    }
}

static class Shared
{
    static string Kind(Shape s) => s switch
    {
        Circle c => $"circle r{c.Radius}",
        Square q when q.Side > 2 => "big square",
        Square => "square",
        _ => "group",
    };

    static string NameOf(INamed n) => n.Name;

    // shared objects with a base class, an interface and virtual methods: a tree of shapes
    static void Families()
    {
        var c = new Circle("c", 1);
        var q = new Square("q", 2);
        var inner = new Group("inner");
        var outer = new Group("outer");
        inner.Add(c);
        inner.Add(q);
        outer.Add(inner);
        outer.Add(new Square("big", 3));
        var all = new List<Shape> { c, q, inner, outer };
        q.Side = 4;
        c.Hit();
        c.Hit();
        q.Hit();
        foreach (var s in all) Console.WriteLine($"{s.Describe()} hits {s.Hits} {Kind(s)} {NameOf(s)}");
        if (all[0] is Circle round) round.Radius = 2;
        Console.WriteLine($"{outer.Area()} {c.Parent == inner} {inner.Parent!.Name} {outer.Parts[1] is Square}");
    }

    static int Sum(Node? head)
    {
        var sum = 0;
        var cur = head;
        while (cur != null)
        {
            sum += cur.Value;
            cur = cur.Next;
        }
        return sum;
    }

    static Tree Leaf(string name, Tree parent)
    {
        var t = new Tree { Name = name };
        t.Parent = parent;
        return t;
    }

    // a linked list, a tree that knows its parent, a generic cell, objects as dictionary values
    static void Links()
    {
        var head = new Node(1);
        var second = new Node(2);
        head.Next = second;
        second.Next = new Node(3);
        Console.WriteLine(Sum(head));
        second.Value = 20;
        Console.WriteLine($"{Sum(head)} {head.Next!.Value}");

        var root = new Tree { Name = "root" };
        root.Left = Leaf("left", root);
        root.Right = Leaf("right", root);
        root.Left!.Left = Leaf("deep", root.Left);
        Console.WriteLine($"{root.Count()} {root.Left!.Left!.Parent!.Name} {root.Right!.Parent == root}");

        var words = new Cell<string>("a");
        words.Next = new Cell<string>("b");
        var w = words;
        var text = "";
        while (w != null) { text += w.Value; w = w.Next; }
        Console.WriteLine(text);

        var byName = new Dictionary<string, Account>();
        var acc = new Account { Owner = "ana" };
        byName["ana"] = acc;
        var list = new List<Account> { acc };
        acc.Deposit(10.5);
        byName["ana"].Deposit(1);
        try { list[0].Deposit(-1); }
        catch (ArgumentException e) { Console.WriteLine(e.Message); }
        Console.WriteLine($"{acc.Balance} {list[0].Balance} {byName["ana"].Owner}");
    }

    static void Rename(Person p, string name) { p.Name = name; }

    static Person Oldest(List<Person> people)
    {
        var best = people[0];
        foreach (var p in people)
            if (p.Age > best.Age) best = p;
        return best;
    }

    static void Main()
    {
        var ana = new Person("Ana", 34);
        var beto = new Person("Beto", 15);
        var carla = new Person("Carla", 52);

        // one object in two lists
        var everyone = new List<Person> { ana, beto, carla };
        var adults = new List<Person>();
        foreach (var p in everyone)
            if (p.Age >= 18) adults.Add(p);
        adults[0].Birthday();
        Console.WriteLine($"{ana.Age} {everyone[0].Age} {adults[0].Age} {adults.Count}");

        // two names for one object
        var same = ana;
        same.Name = "Ana María";
        Rename(beto, "Roberto");
        Console.WriteLine($"{ana.Name}, {everyone[1].Name}, {same == ana}, {ana == beto}");

        // objects that know each other
        ana.Befriend(beto);
        ana.Befriend(carla);
        beto.Befriend(carla);
        carla.Birthday();
        Console.WriteLine($"{ana.Friends.Count} {beto.Friends.Count} {carla.Friends.Count} {ana.OldestFriendAge()} {beto.Friends[0].Label}");

        // a list and a field
        var team = new Team { Name = "Core" };
        team.Members.Add(ana);
        team.Members.Add(beto);
        team.Lead = ana;
        beto.Boss = ana;
        ana.Notes.Add("leads Core");
        ana.Age += 10;
        if (team.Lead != null) Console.WriteLine($"{team.Name}: lead {team.Lead.Label}, {team.Members[0].Notes[0]}");
        if (beto.Boss != null) Console.WriteLine($"{beto.Name} reports to {beto.Boss.Name}");
        Console.WriteLine(carla.Boss == null ? "Carla has no boss" : "Carla has a boss");

        var oldest = Oldest(everyone);
        oldest.Notes.Add("the oldest");
        Console.WriteLine($"{oldest.Name} {carla.Notes.Count} {everyone.Contains(carla)} {adults.IndexOf(carla)} {everyone.IndexOf(oldest)}");

        everyone.Remove(beto);
        Console.WriteLine($"{everyone.Count} {beto.Label} {team.Members[1].Name}");
        Links();
        Families();
    }
}
