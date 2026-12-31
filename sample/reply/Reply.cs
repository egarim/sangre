// A server whose method reads the request's headers and answers with a status and headers of its own:
// one document that is only replaced when the request names the revision it read (If-Match), as an API does.
//   PORT=18840 ./out/reply/reply      sample/reply/check.sh 18840 ./out/reply/reply
using System;
using System.IO;
using Sangre;

static class Reply
{
    static string Answer(string method, string url, string token, string headers, string body)
    {
        if (url != "/note") return "";
        if (token != "letmein") return Http.Reply(401, "{\"error\":\"Not authenticated\"}");
        var file = Environment.GetEnvironmentVariable("NOTE") ?? "out/reply/note.txt";
        var kept = File.Exists(file) ? File.ReadAllText(file) : "0\n";
        var revision = int.Parse(kept.Substring(0, kept.IndexOf('\n')));
        var text = kept.Substring(kept.IndexOf('\n') + 1);
        if (method == "GET") return Http.ReplyWith(200, text, new[] { "ETag", $"{revision}", "X-App", Json.Text(headers, "X-App-Id") });
        if (method == "DELETE") { File.Delete(file); return Http.Reply(204, ""); }
        if (method != "PUT") return Http.Reply(405, "");
        if (!Json.Has(headers, "If-Match")) return Http.Reply(400, "{\"error\":\"Invalid request\",\"detail\":\"If-Match is required.\"}");
        if (Json.Text(headers, "If-Match") != $"{revision}")
            return Http.Reply(409, $"{{\"error\":\"Conflict\",\"currentRevision\":{revision}}}");
        File.WriteAllText(file, $"{revision + 1}\n{body}");
        return Http.ReplyWith(200, body, new[] { "ETag", $"{revision + 1}" });
    }

    static void Main()
    {
        var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "18840");
        Console.WriteLine($"serving on port {port}");
        Http.Serve(port, Answer, new[] { "If-Match", "X-App-Id" });
    }
}
