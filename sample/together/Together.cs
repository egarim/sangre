// Http.ServeTogether: GET requests are answered several at a time, any other request alone.
// POST /add reads a number, waits a moment and writes it back one higher: with Http.ServeMany two of these at once
// would both read the same number and one would be lost. GET /slow takes 300 ms: eight of them take 300 ms, not 2400.
using System;
using System.Threading;
using Sangre;

static class Together
{
    static string Answer(string method, string url, string token, string headers, string body)
    {
        if (url == "/slow") { Thread.Sleep(300); return "slept"; }
        // A read that writes the first time it is asked: it asks to be run alone, and then makes the document once.
        if (url == "/first")
        {
            var made = Store.Answer("GET", "app://db/first", "");
            if (Json.Count(made, "") > 0) return "made " + Json.Count(made, "");
            if (Json.Text(headers, "Sangre-Alone") != "true") return Http.Alone();
            Thread.Sleep(20);
            Store.Answer("POST", "app://db/first", "{}");
            return "made 1";
        }
        if (url == "/count") return Store.Answer("GET", "app://db/count/1", "");
        if (method == "POST" && url == "/add")
        {
            var now = (int)Json.Number(Store.Answer("GET", "app://db/count/1", ""), "n");
            Thread.Sleep(20);
            return Store.Answer("PUT", "app://db/count/1", $"{{\"n\":{now + 1}}}");
        }
        return "";
    }

    static void Main()
    {
        var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "18832");
        Console.WriteLine($"serving on port {port}");
        Http.ServeTogether(port, Answer, new string[0]);
    }
}
