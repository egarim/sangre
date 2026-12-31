// One program, every role, chosen by DO:
//   DO=hub   PORT=18801 TOKEN=secret            the hub: it keeps everybody's changes and hands them on
//   DO=node  PORT=18802 HUB=... TOKEN=secret    a node that answers requests: it takes the others' changes before
//                                               each one and sends its own after each change
//   DO=balancer PORT=18800 NODES=http://127.0.0.1:18802,http://127.0.0.1:18803 TOKEN=secret
//                                               one address for all the nodes: each request goes to the next node,
//                                               and past any node that does not answer
//   DO=add   NAME=Ana SEATS=12                  saves a customer here
//   DO=sync  HUB=http://127.0.0.1:18801/data TOKEN=secret    sends this node's changes, takes the others'
//   DO=syncframework SERVER=http://127.0.0.1:18820/Sync SERVERNODE=sangre    the same, through a SyncFramework server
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
    static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? "";

    // What Http.Serve calls, for the three roles that serve.
    static string Reply(string method, string url, string body)
    {
        var role = Env("DO");
        if (role == "balancer") return Balance(method, url, body);
        if (role != "node") return Deltas.Answer(method, url, body);
        if (method == "GET") Deltas.Sync("app://data", Env("HUB"), Env("TOKEN"));
        var answer = Deltas.Answer(method, url, body);
        if (method != "GET") Deltas.Sync("app://data", Env("HUB"), Env("TOKEN"));
        return answer;
    }

    // The request goes to the node whose turn it is; a node that cannot be reached is passed over.
    // ponytail: one request at a time, and a node on a machine that is off is waited for until the connection
    // gives up. Remember who is away for a while if that shows.
    static string Balance(string method, string url, string body)
    {
        var nodes = Env("NODES").Split(',');
        string[] headers = { "Authorization", "Bearer " + Env("TOKEN") };
        var turn = (int)Json.Number(Store.Answer("GET", "app://data/turn/1", ""), "next");
        // The address arrives with its %XX read back: the values after each = are written that way again.
        var ask = url.IndexOf('?');
        var address = ask < 0 ? url : url.Substring(0, ask);
        if (ask >= 0)
        {
            var parts = url.Substring(ask + 1).Split('&');
            for (var i = 0; i < parts.Length; i++)
            {
                var eq = parts[i].IndexOf('=');
                address += (i == 0 ? "?" : "&") + (eq < 0 ? parts[i] : parts[i].Substring(0, eq + 1) + Http.Escape(parts[i].Substring(eq + 1)));
            }
        }
        for (var i = 0; i < nodes.Length; i++)
        {
            var at = (turn + i) % nodes.Length;
            var (status, text) = Http.Ask(method, nodes[at] + address, headers, body);
            if (status == 0) { Console.WriteLine($"  node {at + 1} does not answer"); continue; }
            Store.Answer("PUT", "app://data/turn/1", $"{{\"next\":{(at + 1) % nodes.Length}}}");
            Console.WriteLine($"  {method} {url} -> node {at + 1}");
            return text;
        }
        return "";
    }

    static void Main()
    {
        var what = Environment.GetEnvironmentVariable("DO") ?? "list";
        var token = Environment.GetEnvironmentVariable("TOKEN") ?? "";
        if (what == "hub" || what == "node" || what == "balancer")
        {
            var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "18801");
            Console.WriteLine($"{what} on port {port}");
            // The balancer only passes requests on, so it takes several at a time. A hub or a node reads and then
            // writes its store for one request, so it takes them one by one.
            if (what == "balancer") Http.ServeMany(port, Reply, token);
            else Http.Serve(port, Reply, token);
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
        if (what == "syncframework")
        {
            var (sent, taken) = SyncFramework.Exchange("app://data", Env("SERVER"), Env("SERVERNODE"));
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
