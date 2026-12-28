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

        // A server inside the program: requests to app://data never leave it. Store.Answer keeps each collection in a file.
        Http.Local("app://data", Store.Answer);
        File.WriteAllText(Store.File("customers"), "[]");
        Console.WriteLine(Http.Post("app://data/customers", "{\"name\":\"Ana\",\"seats\":12}"));
        Console.WriteLine(Http.Post("app://data/customers", "{\"name\":\"Bruno\",\"seats\":3}"));
        var all = Http.Get("app://data/customers");
        Console.WriteLine($"{Json.Count(all, "")} customers: {all}");
        Console.WriteLine($"number 2 is {Json.Text(Http.Get("app://data/customers/2"), "name")}");
        Http.Send("DELETE", "app://data/customers/1", new string[0], "");
        var (status, gone) = Http.Ask("GET", "app://data/customers/1", new string[0], "");
        Console.WriteLine($"after the delete: status {status}, body '{gone}', left: {Http.Get("app://data/customers")}");

        // The network part prints the same on .NET and native only while the server answers the same; test.sh leaves it out.
        var live = Environment.GetEnvironmentVariable("SANGRE_WEB") ?? "";
        if (live != "1") return;
        var echo = Http.Send("POST", "https://httpbin.org/post", new[] { "X-From", "sangre" }, body);
        Console.WriteLine($"server saw: {Json.Text(echo, "json.name")} / {Json.Text(echo, "headers.X-From")}");
        var (lost, nothing) = Http.Ask("GET", "https://nope.invalid/", new string[0], "");
        var (missing, page) = Http.Ask("GET", "https://httpbin.org/status/404", new string[0], "");
        Console.WriteLine($"no such host: status {lost}, body '{nothing}'; a page that is not there: status {missing}");
    }
}

// Collections of JSON documents, one file each. GET /name lists, GET /name/id reads one, POST /name adds (and numbers
// it), DELETE /name/id removes. "" is "not found".
// ponytail: the whole file is read and written on every request; fine for hundreds of documents, SQLite after that.
static class Store
{
    public static string File(string collection) => $"out/store-{collection}.json";

    public static string Answer(string method, string url, string body)
    {
        var parts = url.Substring("app://data".Length).Split('/');   // "", "customers", "2"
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
