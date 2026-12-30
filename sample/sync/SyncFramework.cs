// The same push and fetch as SyncFrameworkHttpClient of BIT.Data.Sync (github.com/egarim/SyncFramework), so a
// node syncs through a server made with BIT.Data.Sync.AspNetCore, beside .NET apps that use the library itself.
// A delta's Operation is bytes that only the nodes read: here the change as Deltas writes it,
// {"method":"PUT","path":"/customer/101","body":{...}}. A node that keeps SQL in its deltas cannot read these, nor
// this node its.
using System;
using Sangre;

static class SyncFramework
{
    static string Identity() => Environment.GetEnvironmentVariable("SANGRE_NODE") ?? "1";

    // `server` is the controller's address, for example http://host/Sync, and `node` the server node's name.
    public static (int Sent, int Taken) Exchange(string local, string server, string node)
    {
        string[] headers = { "NodeId", node };
        var state = Store.Answer("GET", local + "/syncstate/2", "");
        var pushed = (long)Json.Number(state, "pushed");
        var index = Json.Text(state, "index") == "" ? "0" : Json.Text(state, "index");
        var mine = Store.Answer("GET", $"{local}/deltas?after={pushed}&where=node = '{Identity()}'", "");
        var sent = Json.Count(mine, "");
        if (sent > 0)
        {
            var list = "";
            for (var i = 0; i < sent; i++)
            {
                var change = $"{{\"method\":{Json.Quote(Json.Text(mine, $"{i}.method"))},\"path\":{Json.Quote(Json.Text(mine, $"{i}.path"))},\"body\":{Json.Raw(mine, $"{i}.body")}}}";
                // ponytail: no Date or Epoch is sent, so the server stamps its own time; send the node's when a server judges by it
                list += $"{(i == 0 ? "" : ",")}{{\"DeltaId\":\"{Identity()}-{Json.Text(mine, $"{i}.id")}\",\"Identity\":\"{Identity()}\",\"Operation\":{Json.Bytes(change)}}}";
            }
            if (Json.Text(Http.Send("POST", server + "/Push", headers, $"[{list}]"), "Success") != "true") return (0, 0);   // try again later
            pushed = (long)Json.Number(mine, $"{sent - 1}.id");
            Store.Answer("PUT", local + "/syncstate/2", $"{{\"pushed\":{pushed},\"index\":\"{index}\"}}");
        }
        var theirs = Http.Send("GET", $"{server}/Fetch?startIndex={index}&identity={Identity()}", headers, "");
        var taken = Json.Count(theirs, "Deltas");
        for (var i = 0; i < taken; i++)
        {
            var change = Json.FromBytes(Json.Raw(theirs, $"Deltas.{i}.Operation"));
            Deltas.Answer("POST", local + "/deltas", $"{{\"node\":{Json.Quote(Json.Text(theirs, $"Deltas.{i}.Identity"))},{change.Substring(1)}");
            index = Json.Text(theirs, $"Deltas.{i}.Index");
            Store.Answer("PUT", local + "/syncstate/2", $"{{\"pushed\":{pushed},\"index\":\"{index}\"}}");
        }
        return (sent, taken);
    }
}
