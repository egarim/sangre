// Inheritance and interfaces as C# has them: a base class, abstract and virtual methods, overrides, base calls,
// an interface over unrelated classes, and `is` to ask what an object is.
// `sangre build sample/Shapes.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

interface IPriced
{
    string Label { get; }
    int Price();
}

abstract class Shape
{
    public string Name = "shape";
    public int Moves;

    protected Shape(string name) { Name = name; }

    public abstract double Area();
    public virtual string Describe() => $"{Name} with area {Area()}";
    public void Move() { Moves++; }
}

class Circle : Shape
{
    public double Radius;

    public Circle(double radius) : base("circle") { Radius = radius; }

    public override double Area() => 3 * Radius * Radius;
}

class Rect : Shape
{
    public double Width;
    public double Height;

    public Rect(double width, double height) : base("rect")
    {
        Width = width;
        Height = height;
    }

    public override double Area() => Width * Height;
    public override string Describe() => base.Describe() + $", {Width} by {Height}";
}

class Square : Rect
{
    public Square(double side) : base(side, side) { Name = "square"; }

    public override string Describe() => $"a square of {Width}";
}

class Book : IPriced
{
    public string Label { get; set; } = "book";
    public int Pages = 100;

    public int Price() => Pages / 10;
}

class Ticket : IPriced
{
    public string Label { get; set; } = "ticket";
    public bool Vip;
    public int Sold;

    public int Price()
    {
        Sold++;
        return Vip ? 90 : 30;
    }
}

static class Shapes
{
    static double Total(List<Shape> shapes)
    {
        double total = 0;
        foreach (var shape in shapes) total += shape.Area();
        return total;
    }

    static int Bill(List<IPriced> items)
    {
        var sum = 0;
        for (int i = 0; i < items.Count; i++) sum += items[i].Price();
        return sum;
    }

    static string Kind(Shape shape)
    {
        if (shape is Square) return "a square";
        if (shape is Rect r) return $"a rect {r.Width} wide";
        if (shape is Circle c) return $"a circle of radius {c.Radius}";
        return "something else";
    }

    static void Main()
    {
        var shapes = new List<Shape> { new Circle(2), new Rect(2, 5), new Square(3) };
        foreach (var shape in shapes) Console.WriteLine(shape.Describe());
        Console.WriteLine(Total(shapes));
        foreach (var shape in shapes) Console.WriteLine(Kind(shape));

        shapes[0].Move();
        shapes[0].Move();
        shapes[2].Name = "big square";
        Console.WriteLine($"{shapes[0].Name} moved {shapes[0].Moves} times, {shapes[2].Name} {shapes[2].Moves} times");

        Shape one = new Rect(4, 4);
        Console.WriteLine($"{one.Area()} {one is Rect} {one is Square} {one is Circle}");

        var items = new List<IPriced> { new Book { Pages = 250 }, new Ticket { Vip = true }, new Ticket { Label = "matinee" } };
        Console.WriteLine(Bill(items));
        Console.WriteLine(Bill(items));
        foreach (var item in items) Console.WriteLine($"{item.Label}: {item.Price()}");
        IPriced last = new Book { Label = "atlas", Pages = 900 };
        Console.WriteLine($"{last.Label} costs {last.Price()}, is a book: {last is Book}, is a ticket: {last is Ticket}");
    }
}
