// The entry point. Product and Catalog live in their own files.
using System;

static class Program
{
    static void Report(Catalog catalog)
    {
        foreach (var p in catalog.Products) Console.WriteLine($"  {p.Name}: {p.Stock} left at {p.Price}");
    }

    static void Main()
    {
        var catalog = new Catalog();
        catalog.Add("pan", 1.5, 10);
        catalog.Add("vino", 12.25, 3);

        var money = catalog.Sell("pan", 4) + catalog.Sell("vino", 2);
        Console.WriteLine($"sold for {money}, a third wine sale gives {catalog.Sell("vino", 2)}, cheese gives {catalog.Sell("queso", 1)}");
        Report(catalog);
    }
}
