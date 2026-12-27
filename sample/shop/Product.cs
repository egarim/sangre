class Product
{
    public string Name;
    public double Price;
    public int Stock;

    public Product(string name, double price, int stock)
    {
        Name = name;
        Price = price;
        Stock = stock;
    }

    public bool Take(int units)
    {
        if (units > Stock) return false;
        Stock -= units;
        return true;
    }
}
