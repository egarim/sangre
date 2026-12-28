// Not a toy subset: classes, lists, LINQ, lambdas, tuples, a dictionary.
using System;
using System.Collections.Generic;
using System.Linq;

class Order
{
    public string Customer = "";
    public string Item = "";
    public int Units;
    public double Price;
    public double Total() => Units * Price;
}

static class Orders
{
    static (string Name, double Spent) Best(List<Order> orders)
    {
        var spent = new Dictionary<string, double>();
        foreach (var o in orders) spent[o.Customer] = spent.GetValueOrDefault(o.Customer) + o.Total();
        var name = spent.Keys.OrderByDescending(k => spent[k]).First();
        return (name, spent[name]);
    }

    static void Main()
    {
        var orders = new List<Order>
        {
            new Order { Customer = "Ana",   Item = "Keyboard", Units = 2, Price = 49.5 },
            new Order { Customer = "Bruno", Item = "Monitor",  Units = 1, Price = 310 },
            new Order { Customer = "Ana",   Item = "Mouse",    Units = 3, Price = 19.9 },
            new Order { Customer = "Carla", Item = "Laptop",   Units = 1, Price = 1250 },
            new Order { Customer = "Bruno", Item = "Cable",    Units = 5, Price = 4.2 },
        };

        Func<Order, bool> big = o => o.Total() > 100;
        var (best, spent) = Best(orders);

        Console.WriteLine($"Orders: {orders.Count}, big ones: {orders.Count(o => big(o))}");
        Console.WriteLine($"Revenue: {orders.Sum(o => o.Total())}");
        Console.WriteLine($"Best customer: {best} ({spent})");
        foreach (var o in orders.OrderByDescending(o => o.Total()).Take(3))
            Console.WriteLine($"  {o.Customer} bought {o.Units} x {o.Item}");
    }
}
