// One program, three roles, chosen by DO:
//   DO=hub   PORT=18801 TOKEN=secret            the hub: it keeps everybody's changes and hands them on
//   DO=add   NAME=Ana SEATS=12                  saves a customer here
//   DO=sync  HUB=http://127.0.0.1:18801/data TOKEN=secret    sends this node's changes, takes the others'
//   DO=list                                     the customers here         DO=log    the changes here
// SANGRE_NODE is the node's number, 1 to 99, and SANGRE_STORE its folder.
using System;
using Sangre;

class Customer : Persistent
{
    public string Name = "";
    public int Seats;
}

static class Node
{
    static void Main()
    {
        var what = Environment.GetEnvironmentVariable("DO") ?? "list";
        var token = Environment.GetEnvironmentVariable("TOKEN") ?? "";
        if (what == "hub")
        {
            var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "18801");
            Console.WriteLine($"hub on port {port}");
            Http.Serve(port, Deltas.Answer, token);
        }
        Http.Local("app://data", Deltas.Answer);
        var session = new Session("app://data");
        if (what == "add")
        {
            var customer = new Customer { Name = Environment.GetEnvironmentVariable("NAME") ?? "", Seats = int.Parse(Environment.GetEnvironmentVariable("SEATS") ?? "0") };
            session.Save(customer);
            Console.WriteLine($"saved {customer.Name} as number {customer.Id}");
        }
        if (what == "sync")
        {
            var (sent, taken) = Deltas.Sync("app://data", Environment.GetEnvironmentVariable("HUB") ?? "", token);
            Console.WriteLine($"sent {sent}, took {taken}");
        }
        if (what == "list")
            foreach (var c in session.Query<Customer>("")) Console.WriteLine($"  {c.Id} {c.Name}, {c.Seats} seats");
        if (what == "log")
        {
            var log = Http.Get("app://data/deltas");
            for (var i = 0; i < Json.Count(log, ""); i++)
                Console.WriteLine($"  {Json.Text(log, $"{i}.id")}: node {Json.Text(log, $"{i}.node")} {Json.Text(log, $"{i}.method")} {Json.Text(log, $"{i}.path")} {Json.Raw(log, $"{i}.body")}");
        }
    }
}
