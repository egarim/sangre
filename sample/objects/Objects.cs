// Objects that save themselves, the way XPO taught it: a class, a session, criteria. `sangre build sample/objects`
// makes it native; `dotnet run --project sample/objects` runs the same file on .NET.
using System;
using Sangre;

class Customer : Persistent
{
    public string Name = "";
    public string Team = "";
    public int Seats;
    public double Credit;
    public bool Active;
}

class Invoice : Persistent
{
    public long Customer;      // the Id of a Customer
    public string Concept = "";
    public double Total;
}

static class Objects
{
    static void Main()
    {
        Http.Local("app://data", Store.Answer);          // the database is inside the program
        var session = new Session("app://data");

        string[] names = { "Ana", "Bruno", "Carla", "Dario", "Elena" };
        for (var i = 0; i < names.Length; i++)
        {
            var customer = new Customer { Name = names[i], Team = i % 2 == 0 ? "red" : "blue", Seats = 4 * (i + 1), Credit = 100.5 * i, Active = i != 3 };
            session.Save(customer);
            Console.WriteLine($"saved {customer.Name} as number {customer.Id}");
        }

        var big = session.Query<Customer>("Seats >= 10 and Active = true");
        Console.WriteLine($"{big.Count} active customers with 10 seats or more:");
        foreach (var c in big) Console.WriteLine($"  {c.Id} {c.Name}, {c.Team}, {c.Seats} seats, credit {c.Credit}");

        var ana = session.Find<Customer>(1)!;   // `!`: it is there. Without it, Find gives null for an Id nobody has.
        ana.Seats = 40;
        ana.Name = "Ana \"the first\"";
        session.Save(ana);
        var again = session.Find<Customer>(1)!;
        Console.WriteLine($"number 1 is now {again.Name} with {again.Seats} seats");

        var invoice = new Invoice { Customer = 1, Concept = "Licences", Total = 1250.75 };
        session.Save(invoice);
        var hers = session.Query<Invoice>("Customer = 1");
        Console.WriteLine($"{hers.Count} invoice for customer 1: {hers[0].Concept}, {hers[0].Total}");

        var bruno = session.Find<Customer>(2)!;
        session.Delete(bruno);
        Console.WriteLine($"after deleting Bruno: {session.Query<Customer>("").Count} customers, number 2 is {(session.Find<Customer>(2) == null ? "gone" : "still there")}");
        Console.WriteLine($"red team: {session.Query<Customer>("Team = 'red'").Count}, names with 'a': {session.Query<Customer>("Name contains 'a'").Count}");

        // A document's key may start with a digit; in an object such a step is a name, in a list a place.
        var byKey = "{\"42\":7,\"9f3a\":{\"rows\":[5,6]},\"rows\":[{\"7\":\"seven\"}]}";
        Console.WriteLine($"by key: {Json.Raw(byKey, "42")}, {Json.Raw(byKey, "9f3a.rows.1")}, {Json.Text(byKey, "rows.0.7")}, missing '{Json.Raw(byKey, "1")}', past the end '{Json.Raw(byKey, "9f3a.rows.2")}'");
        // A hidden field: typing and deleting at the end, a letter of two bytes, and a change in the middle.
        Console.WriteLine($"hidden: '{Secret.Typed("", "a")}' '{Secret.Typed("abc", "***d")}' '{Secret.Typed("abc", "**")}' '{Secret.Typed("añb", "**")}' '{Secret.Typed("añ", "**o")}' '{Secret.Typed("abc", "")}' '{Secret.Typed("abc", "*x**")}' '{Secret.Typed("abc", "xyz")}'");
    }
}
