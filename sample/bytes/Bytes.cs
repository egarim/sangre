// A server that is sent a file and gives it back, byte for byte: the body's bytes arrive as base64 under
// "Sangre-Body-Base64" (asked for in Http.Serve), and Http.ReplyFile answers with a file's bytes.
using System;
using Sangre;

static class Bytes
{
    static string Folder() => Environment.GetEnvironmentVariable("FOLDER") ?? "out";

    static string Answer(string method, string url, string token, string headers, string body)
    {
        if (url == "/handed") return Http.ReplyBytes(200, Files.ToBase64(Folder() + "/kept.bin"), new[] { "Content-Type", "image/png" });
        if (url != "/file") return "";
        if (method == "PUT")
        {
            var sent = Json.Text(headers, "Sangre-Body-Base64");
            return Files.FromBase64(Folder() + "/kept.bin", sent) ? $"kept, {sent.Length} characters of base64, {(body == "" ? "not text" : "also readable as text")}" : Http.Reply(500, "not kept");
        }
        return Http.ReplyFile(200, Folder() + "/kept.bin", new[] { "Content-Type", Json.Text(headers, "Accept") == "" ? "application/octet-stream" : Json.Text(headers, "Accept") });
    }

    static void Main()
    {
        var port = int.Parse(Environment.GetEnvironmentVariable("PORT") ?? "18834");
        Console.WriteLine($"serving on port {port}");
        Http.Serve(port, Answer, new[] { "Accept", "Sangre-Body-Base64" });
    }
}
