// A document server in a dozen lines: the ready store, answering other programs.
//   SERVER_TOKEN=secret ./out/server/server
//   curl -H "Authorization: Bearer secret" -d '{"name":"Ana"}' http://127.0.0.1:8787/data/people
// It listens on this machine only. Http.ServeAll listens for other machines too, and needs the token.
using System;
using Sangre;

static class Server
{
    static void Main()
    {
        var token = Environment.GetEnvironmentVariable("SERVER_TOKEN") ?? "";
        var port = Environment.GetEnvironmentVariable("SERVER_PORT") ?? "";
        Console.WriteLine($"serving documents on port {(port == "" ? "8787" : port)}{(token == "" ? ", with no token" : "")}");
        Http.Serve(port == "" ? 8787 : int.Parse(port), Store.Answer, token);
    }
}
