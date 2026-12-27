using System.Collections.Generic;

class Catalog
{
    public List<Product> Products = new List<Product>();

    public void Add(string name, double price, int stock) { Products.Add(new Product(name, price, stock)); }

    public int Find(string name)
    {
        for (int i = 0; i < Products.Count; i++)
            if (Products[i].Name == name) return i;
        return -1;
    }

    // Sells from stock; the answer is the money taken, or 0 when there is not enough.
    public double Sell(string name, int units)
    {
        var at = Find(name);
        if (at < 0 || !Products[at].Take(units)) return 0;
        return Products[at].Price * units;
    }
}
