// JSON by path, and a request to a server. `sangre build sample/web`.
using System;
using System.IO;
using Sangre;

static class Web
{
    static void Main()
    {
        var order = "{ \"customer\": \"Carla\", \"paid\": true, \"note\": null, \"total\": 1250.5,"
            + " \"lines\": [ { \"item\": \"Laptop\", \"units\": 1 }, { \"item\": \"Señal \\\"HDMI\\\"\", \"units\": 2 } ] }";
        Console.WriteLine($"{Json.Text(order, "customer")} owes {Json.Number(order, "total")}; paid: {Json.Text(order, "paid")}; note: '{Json.Text(order, "note")}'");
        Console.WriteLine($"{Json.Count(order, "lines")} lines, {Json.Count(order, "")} fields: {string.Join(", ", Json.Keys(order, ""))}");
        for (var i = 0; i < Json.Count(order, "lines"); i++)
            Console.WriteLine($"  {Json.Number(order, $"lines.{i}.units")} x {Json.Text(order, $"lines.{i}.item")}");
        Console.WriteLine($"{Json.Raw(order, "lines.0")} | has tax: {Json.Has(order, "tax")} | missing: '{Json.Text(order, "lines.7.item")}' {Json.Number(order, "nope")}");
        var body = $"{{\"name\":{Json.Quote("Ana \"la jefa\"\nLópez")},\"age\":41}}";
        Console.WriteLine(body);
        Console.WriteLine($"round trip: {Json.Text(body, "name")}, {Json.Number(body, "age")}; bad JSON: '{Json.Text("{ not json", "a")}'");

        // A server inside the program: requests to app://data never leave it. FileStore.Answer, below, is written by hand and keeps each collection in one file.
        Http.Local("app://files", FileStore.Answer);
        File.WriteAllText(FileStore.File("customers"), "[]");
        Console.WriteLine(Http.Post("app://files/customers", "{\"name\":\"Ana\",\"seats\":12}"));
        Console.WriteLine(Http.Post("app://files/customers", "{\"name\":\"Bruno\",\"seats\":3}"));
        var all = Http.Get("app://files/customers");
        Console.WriteLine($"{Json.Count(all, "")} customers: {all}");
        Console.WriteLine($"number 2 is {Json.Text(Http.Get("app://files/customers/2"), "name")}");
        Http.Send("DELETE", "app://files/customers/1", new string[0], "");
        var (status, gone) = Http.Ask("GET", "app://files/customers/1", new string[0], "");
        Console.WriteLine($"after the delete: status {status}, body '{gone}', left: {Http.Get("app://files/customers")}");

        // The ready store: Sangre's own handler, on Blood's kv store. Documents stay on disk; a page is read from its place.
        // SANGRE_STORE names its folder; test.sh gives each side an empty one.
        Http.Local("app://data", Store.Answer);
        for (var i = 1; i <= 30; i++)
            Http.Post("app://data/people", $"{{\"name\":\"Person {i}\",\"team\":\"{(i % 3 == 0 ? "red" : "blue")}\"}}");
        Console.WriteLine(Http.Get("app://data/people/7"));
        Console.WriteLine($"a page: {Http.Get("app://data/people?after=10&limit=3")}");
        Console.WriteLine($"red, two of them: {Http.Get("app://data/people?team=red&limit=2")}");
        Console.WriteLine(Http.Send("PUT", "app://data/people/7", new string[0], "{\"name\":\"Seven\",\"team\":\"red\"}"));
        Http.Send("DELETE", "app://data/people/8", new string[0], "");
        var (code, none) = Http.Ask("GET", "app://data/people/8", new string[0], "");
        Console.WriteLine($"8 is gone: status {code}; {Json.Count(Http.Get("app://data/people"), "")} left; red now: {Json.Count(Http.Get("app://data/people?team=red"), "")}");
        Console.WriteLine($"next is number {Json.Text(Http.Post("app://data/people", "{}"), "id")}; no such collection: {Http.Get("app://data/nobody")}");

        // Criteria: a filter written as text, in the address or against one document.
        Console.WriteLine($"where: {Http.Get("app://data/people?limit=2&where=team = 'red' and id > 20")}");
        Console.WriteLine($"where, with or and not: {Json.Count(Http.Get("app://data/people?where=(id <= 3 or name endswith '30') and not team = 'red'"), "")}");
        var doc = "{ \"name\": \"Ana O'Neil\", \"seats\": 12.5, \"active\": true, \"boss\": null, \"address\": { \"city\": \"San Salvador\" } }";
        foreach (var criteria in new[] { "seats > 12 and seats < 13", "name = 'Ana O''Neil'", "[address.city] startswith 'San' AND active = true",
            "boss = null", "boss != null", "age > 5", "age != 5", "name contains 'x' or not (seats >= 13)", "seats = 'twelve'", "name >= 'Am' and name < 'Ao'", "" })
            Console.WriteLine($"  {criteria} -> {Json.Matches(doc, criteria)}");

        // Order, pages, indexes, several writes at once and a backup, inside the program...
        Shop("app://data", "");
        // ...and the same against a server (sample/server), when SANGRE_SERVER names one: http://127.0.0.1:8787
        var server = Environment.GetEnvironmentVariable("SANGRE_SERVER") ?? "";
        if (server != "")
        {
            Shop(server + "/data", Environment.GetEnvironmentVariable("SERVER_TOKEN") ?? "");
            var (refused, why) = Http.Ask("GET", server + "/data/shop", new[] { "Authorization", "Bearer wrong" }, "");
            var (unsigned, silence) = Http.Ask("GET", server + "/data/shop", new string[0], "");
            Console.WriteLine($"a wrong token: status {refused}; no token: status {unsigned}{why}{silence}");
        }

        // The network part prints the same on .NET and native only while the server answers the same; test.sh leaves it out.
        var live = Environment.GetEnvironmentVariable("SANGRE_WEB") ?? "";
        if (live != "1") return;
        var echo = Http.Send("POST", "https://httpbin.org/post", new[] { "X-From", "sangre" }, body);
        Console.WriteLine($"server saw: {Json.Text(echo, "json.name")} / {Json.Text(echo, "headers.X-From")}");
        var (lost, nothing) = Http.Ask("GET", "https://nope.invalid/", new string[0], "");
        var (missing, page) = Http.Ask("GET", "https://httpbin.org/status/404", new string[0], "");
        Console.WriteLine($"no such host: status {lost}, body '{nothing}'; a page that is not there: status {missing}");
    }

    static string Names(string list)
    {
        var names = "";
        for (var i = 0; i < Json.Count(list, ""); i++) names += (i == 0 ? "" : " ") + Json.Text(list, $"{i}.name");
        return names;
    }

    // The same requests work inside the program (app://data) and against a server (http://...): only the address
    // changes, and what goes over the network has its spaces and signs escaped.
    static void Shop(string at, string token)
    {
        var remote = at.StartsWith("http");
        var headers = new string[0];
        if (token != "") headers = new[] { "Authorization", "Bearer " + token };
        var names = new[] { "saw", "nail", "glue", "rope", "tape", "file" };
        var prices = new[] { "12.5", "0.05", "3", "-1", "null", "3" };
        for (var i = 0; i < names.Length; i++)
            Http.Send("POST", $"{at}/shop", headers, $"{{\"name\":\"{names[i]}\",\"price\":{prices[i]},\"kind\":\"{(i % 2 == 0 ? "tool" : "part")}\"}}");
        Http.Send("POST", $"{at}/shop", headers, "{\"name\":\"gift\"}");

        var down = remote ? Http.Escape("price desc") : "price desc";
        var where = "price >= 3 and kind = 'tool'";
        if (remote) where = Http.Escape(where);
        var byPrice = Names(Http.Send("GET", $"{at}/shop?order=price", headers, ""));
        var dearest = Names(Http.Send("GET", $"{at}/shop?order={down}&limit=2", headers, ""));
        var parts = Names(Http.Send("GET", $"{at}/shop?kind=part&after=2", headers, ""));
        Console.WriteLine($"shop at {(remote ? "a server" : at)}");
        Console.WriteLine($"  by price: {byPrice}; the dearest two: {dearest}; parts after number 2: {parts}");
        Console.WriteLine($"  by name, the second page: {Names(Http.Send("GET", $"{at}/shop?order=name&skip=2&limit=2", headers, ""))}");
        Console.WriteLine($"  tools from 3 up, by price: {Names(Http.Send("GET", $"{at}/shop?order=price&where={where}", headers, ""))}");

        // An index: the same answers, read from the index and not by walking the collection.
        Console.WriteLine($"  {Http.Send("POST", $"{at}/_index", headers, "{\"collection\":\"shop\",\"field\":\"price\"}")}");
        Http.Send("POST", $"{at}/_index", headers, "{\"collection\":\"shop\",\"field\":\"kind\"}");
        Console.WriteLine($"  the same with indexes: {byPrice == Names(Http.Send("GET", $"{at}/shop?order=price", headers, ""))} {dearest == Names(Http.Send("GET", $"{at}/shop?order={down}&limit=2", headers, ""))} {parts == Names(Http.Send("GET", $"{at}/shop?kind=part&after=2", headers, ""))}");
        Http.Send("PUT", $"{at}/shop/2", headers, "{\"name\":\"nail\",\"price\":99,\"kind\":\"part\"}");
        Http.Send("DELETE", $"{at}/shop/1", headers, "");
        Console.WriteLine($"  after a change and a delete: {Names(Http.Send("GET", $"{at}/shop?order=price", headers, ""))}; parts: {Names(Http.Send("GET", $"{at}/shop?kind=part", headers, ""))}");

        // Several writes that happen together or not at all.
        var good = "[{\"method\":\"POST\",\"path\":\"/shop\",\"body\":{\"name\":\"axe\",\"price\":40,\"kind\":\"tool\"}},{\"method\":\"DELETE\",\"path\":\"/shop/3\"},{\"method\":\"PUT\",\"path\":\"/shop/4\",\"body\":{\"name\":\"rope\",\"price\":7,\"kind\":\"part\"}}]";
        Console.WriteLine($"  a batch: {Http.Send("POST", $"{at}/_batch", headers, good)}");
        var bad = "[{\"method\":\"POST\",\"path\":\"/shop\",\"body\":{\"name\":\"ghost\"}},{\"method\":\"PUT\",\"path\":\"/shop/999\",\"body\":{\"name\":\"nobody\"}}]";
        var (failed, nothing) = Http.Ask("POST", $"{at}/_batch", headers, bad);
        Console.WriteLine($"  a batch with one write that cannot be done: status {failed}{nothing}; by price now: {Names(Http.Send("GET", $"{at}/shop?order=price", headers, ""))}");

        // A copy of the whole store, taken while it is in use. A name is used once.
        var (copied, copy) = Http.Ask("POST", $"{at}/_backup", headers, "{\"name\":\"copy1\"}");
        var (again, second) = Http.Ask("POST", $"{at}/_backup", headers, "{\"name\":\"copy1\"}");
        Console.WriteLine($"  backup: status {copied}, {Json.Has(copy, "documents")}; the same name again: status {again}{second}");
        var (nonsense, a) = Http.Ask("POST", $"{at}/shop", headers, "nonsense");
        var (badName, b) = Http.Ask("POST", $"{at}/bad.name", headers, "{}");
        Console.WriteLine($"  a body that is not an object: status {nonsense}{a}; a name with a dot: status {badName}{b}");
    }
}

// Collections of JSON documents, one file each. GET /name lists, GET /name/id reads one, POST /name adds (and numbers
// it), DELETE /name/id removes. "" is "not found".
// ponytail: the whole file is read and written on every request; fine for hundreds of documents, SQLite after that.
static class FileStore
{
    public static string File(string collection) => $"out/store-{collection}.json";

    public static string Answer(string method, string url, string body)
    {
        var parts = url.Substring("app://files".Length).Split('/');   // "", "customers", "2"
        if (parts.Length < 2 || parts[1] == "") return "";
        var file = File(parts[1]);
        var all = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : "[]";
        var count = Json.Count(all, "");
        if (method == "GET" && parts.Length == 2) return all;
        if (method == "POST")
        {
            var next = 1;
            for (var i = 0; i < count; i++) next = Math.Max(next, (int)Json.Number(all, $"{i}.id") + 1);
            var rest = body.Trim().Substring(1).Trim();
            var doc = $"{{\"id\":{next}{(rest == "}" ? "" : ",")}{rest}";
            System.IO.File.WriteAllText(file, count == 0 ? $"[{doc}]" : all.Trim().Substring(0, all.Trim().Length - 1) + $",{doc}]");
            return doc;
        }
        if (parts.Length < 3) return "";
        var kept = "";
        var found = "";
        for (var i = 0; i < count; i++)
        {
            var one = Json.Raw(all, $"{i}");
            if (Json.Text(one, "id") == parts[2]) found = one;
            else kept += (kept == "" ? "" : ",") + one;
        }
        if (method == "DELETE" && found != "") System.IO.File.WriteAllText(file, $"[{kept}]");
        return found;
    }
}
