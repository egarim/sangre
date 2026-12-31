// A server that asks itself: /outer answers with what /inner says. With Http.Serve, one request at a time, the
// inner request would wait for the outer one for ever. Http.ServeMany answers several at once.
//   PORT=18830 ./out/many/many      curl http://127.0.0.1:18830/outer
using System;
using Sangre;

static class Many
{
    static string Answer(string method, string url, string body)
    {
        if (url == "/inner") return "inner";
        if (url == "/outer") return "outer, with " + Http.Get($"http://127.0.0.1:{Environment.GetEnvironmentVariable("PORT") ?? "18830"}/inner");
        return "";
    }

    static void Main()
    {
        var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "18830");
        Console.WriteLine($"serving on port {port}");
        Http.ServeMany(port, Answer);
    }
}
