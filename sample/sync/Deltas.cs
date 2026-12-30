// Every change is a delta: the model of SyncFramework (github.com/egarim/SyncFramework), over Sangre's store.
// Use Deltas.Answer where you would use Store.Answer. It answers the same requests, and beside every change it
// writes one line into the collection "deltas", in the same batch: who made the change (SANGRE_NODE) and what it
// was. Deltas.Sync sends a node's own lines to a hub and takes the others' from it.
using System;
using Sangre;

static class Deltas
{
    static string Me() => Environment.GetEnvironmentVariable("SANGRE_NODE") ?? "1";

    // "app://data/customer/7" or "/data/customer/7" -> ("app://data", "/customer/7")
    static (string Root, string Path) Cut(string url)
    {
        var scheme = url.IndexOf("://");
        var from = scheme < 0 ? (url.StartsWith("/") ? 1 : 0) : scheme + 3;
        var slash = url.IndexOf('/', from);
        if (slash < 0) return (url, "");
        var query = url.IndexOf('?');
        return (url.Substring(0, slash), query < 0 ? url.Substring(slash) : url.Substring(slash, query - slash));
    }

    // The change, and its line in the log, written together or not at all. Gives the document the change left.
    static string Write(string root, string node, string method, string path, string body)
    {
        var change = $"{{\"method\":\"{method}\",\"path\":{Json.Quote(path)},\"body\":{(method == "DELETE" ? "{}" : body)}}}";
        var line = $"{{\"method\":\"POST\",\"path\":\"/deltas\",\"body\":{{\"node\":{Json.Quote(node)},\"method\":\"{method}\",\"path\":{Json.Quote(path)},\"body\":{(method == "DELETE" ? "{}" : body)}}}}}";
        var done = Store.Answer("POST", root + "/_batch", $"[{change},{line}]");
        return done == "" ? "" : Json.Raw(done, "0");
    }

    public static string Answer(string method, string url, string body)
    {
        if (method == "GET") return Store.Answer(method, url, body);
        var (root, path) = Cut(url);
        // A line that another node sends is a change made there: it happens here too, and stays in the log under its name.
        if (path == "/deltas") return method == "POST" ? Write(root, Json.Text(body, "node"), Json.Text(body, "method"), Json.Text(body, "path"), Json.Raw(body, "body")) : "";
        if (path.StartsWith("/_") || path.StartsWith("/syncstate")) return Store.Answer(method, url, body);   // ponytail: a _batch is not logged; send its writes one by one
        if (method == "POST")
        {
            // A new document gets its number here, ending in the node's own two digits, so two nodes never give the same one.
            var last = Store.Answer("GET", root + "/deltas?limit=1&order=id desc", "");
            var next = (long)Json.Number(last, "0.id") + 1;
            return Write(root, Me(), "PUT", $"{path}/{next * 100 + int.Parse(Me())}", body);
        }
        return Write(root, Me(), method, path, body);
    }

    // Sends this node's own lines to the hub, then takes the lines of the others from it. Gives how many went each way.
    public static (int Sent, int Taken) Sync(string local, string hub, string token)
    {
        string[] headers = { "Authorization", "Bearer " + token };
        var state = Store.Answer("GET", local + "/syncstate/1", "");
        var (pushed, pulled) = ((long)Json.Number(state, "pushed"), (long)Json.Number(state, "pulled"));
        var mine = Store.Answer("GET", $"{local}/deltas?after={pushed}&where=node = '{Me()}'", "");
        for (var i = 0; i < Json.Count(mine, ""); i++)
        {
            var line = Json.Raw(mine, i.ToString());
            if (Http.Send("POST", hub + "/deltas", headers, line) == "") return (i, 0);   // the hub is not there: try again later
            pushed = (long)Json.Number(line, "id");
            Store.Answer("PUT", local + "/syncstate/1", $"{{\"pushed\":{pushed},\"pulled\":{pulled}}}");
        }
        var theirs = Http.Send("GET", $"{hub}/deltas?after={pulled}&where={Http.Escape($"node != '{Me()}'")}", headers, "");
        for (var i = 0; i < Json.Count(theirs, ""); i++)
        {
            var line = Json.Raw(theirs, i.ToString());
            Answer("POST", local + "/deltas", line);
            pulled = (long)Json.Number(line, "id");
            Store.Answer("PUT", local + "/syncstate/1", $"{{\"pushed\":{pushed},\"pulled\":{pulled}}}");
        }
        return (Json.Count(mine, ""), Json.Count(theirs, ""));
    }
}
