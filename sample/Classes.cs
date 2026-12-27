// Classes in plain C#: fields, properties, a constructor, methods, objects inside objects and in lists.
// `sangre build sample/Classes.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

class Line
{
    public string Product;
    public int Quantity;
    public double Price;

    public Line(string product, int quantity, double price)
    {
        Product = product;
        Quantity = quantity;
        this.Price = price;
    }

    public double Total => Quantity * Price;

    public void AddOne() { Quantity++; }
}

class Customer
{
    public string Name { get; set; } = "nobody";
    public int Points { get; set; }
}

class Order
{
    public int Number;
    public Customer Buyer = new Customer();
    public List<Line> Lines = new List<Line>();
    bool closed;

    public Order(int number, string buyer)
    {
        Number = number;
        Buyer.Name = buyer;
    }

    public void Add(string product, int quantity, double price)
    {
        if (closed) return;
        Lines.Add(new Line(product, quantity, price));
    }

    public double Total()
    {
        var sum = 0.0;
        foreach (var line in Lines) sum += line.Total;
        return sum;
    }

    public int Units()
    {
        var units = 0;
        for (int i = 0; i < Lines.Count; i++) units += Lines[i].Quantity;
        return units;
    }

    public void Close()
    {
        closed = true;
        Buyer.Points += Units();
    }

    public bool IsClosed => closed;

    public void Print()
    {
        Console.WriteLine($"Order {Number} for {Buyer.Name}: {Lines.Count} lines, {Units()} units, total {Total()}");
        foreach (var line in Lines) Console.WriteLine($"  {line.Quantity} x {line.Product} = {line.Total}");
    }
}

static class Classes
{
    static void Double(Order order)
    {
        foreach (var line in order.Lines) line.Quantity *= 2;
    }

    static double Biggest(List<Order> orders)
    {
        var best = 0.0;
        foreach (var o in orders) best = Math.Max(best, o.Total());
        return best;
    }

    static void Main()
    {
        var order = new Order(1, "Joche");
        order.Add("pan", 2, 1.5);
        order.Add("vino", 1, 12.25);
        order.Print();

        order.Lines[0].AddOne();
        Double(order);
        order.Print();

        order.Close();
        order.Add("queso", 9, 3.0);
        Console.WriteLine($"closed: {order.IsClosed}, lines still {order.Lines.Count}, points {order.Buyer.Points}");

        var orders = new List<Order>();
        orders.Add(order);
        var second = new Order(2, "Ana");
        second.Add("cafe", 4, 2.5);
        orders.Add(second);
        orders[1].Buyer.Points = 7;
        Console.WriteLine($"{orders.Count} orders, biggest total {Biggest(orders)}, Ana has {orders[1].Buyer.Points} points");

        var guest = new Customer { Points = 3 };
        Console.WriteLine($"{guest.Name} has {guest.Points} points");
    }
}
