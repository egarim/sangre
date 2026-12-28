// JSON by path, and a request to a server. `sangre build sample/web`.
using System;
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

        // The network part prints the same on .NET and native only while the server answers the same; test.sh leaves it out.
        var live = Environment.GetEnvironmentVariable("SANGRE_WEB") ?? "";
        if (live != "1") return;
        var echo = Http.Send("POST", "https://httpbin.org/post", new[] { "X-From", "sangre" }, body);
        Console.WriteLine($"server saw: {Json.Text(echo, "json.name")} / {Json.Text(echo, "headers.X-From")}");
        Console.WriteLine($"no such host: '{Http.Get("https://nope.invalid/")}'");
    }
}
