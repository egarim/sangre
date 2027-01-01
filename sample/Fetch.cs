// A window that asks a server for JSON and shows it. `sangre build sample/Fetch.cs`, then run out/fetch/fetch.
// ponytail: the request runs inside On, so the window waits while the server answers. A background request is the upgrade.
using System;
using System.Collections.Generic;
using Sangre;

class State
{
    public List<string> Names = new List<string>();
    public List<string> Dates = new List<string>();
    // `#if SANGRE_WEB` marks what is only for the build for a browser (sangre build --target web).
#if SANGRE_WEB
    public string Note = "Press Load. The page asks for the list.";
#else
    public string Note = "Press Load.";
#endif
}

enum Msg { Load, Clear }

static class Fetch
{
    const string Url = "https://api.github.com/repos/anomalyco/blood/releases?per_page=8";

    static void Load(State s)
    {
        s.Names.Clear();
        s.Dates.Clear();
        var json = Http.Get(Url);
        var count = Json.Count(json, "");
        for (var i = 0; i < count; i++)
        {
            s.Names.Add(Json.Text(json, $"{i}.tag_name"));
            s.Dates.Add(Json.Text(json, $"{i}.published_at").Substring(0, 10));
        }
        s.Note = json == "" ? "The server could not be reached." : $"{count} releases, {json.Length} bytes of JSON.";
    }

    static void Draw(State s, View v)
    {
        v.Row(r =>
        {
            r.Title("Blood releases");
            r.Space();
            r.Button("Load", Msg.Load);
            r.Button("Clear", Msg.Clear, Kind.Secondary);
        });
        v.Muted(s.Note);
        v.Divider();
        for (var i = 0; i < s.Names.Count; i++)
        {
            var name = s.Names[i];
            var date = s.Dates[i];
            v.Row(r =>
            {
                r.Label(name);
                r.Space();
                r.Badge(date, Tone.Accent);
            });
        }
    }

    static void On(ref State s, Msg msg)
    {
        if (msg == Msg.Load) Load(s);
        else
        {
            s.Names.Clear();
            s.Dates.Clear();
            s.Note = "Press Load.";
        }
    }

    // FETCH_LOAD=1 loads before the window opens, for a picture without a click.
    static State Start()
    {
        var s = new State();
        var load = Environment.GetEnvironmentVariable("FETCH_LOAD") ?? "";
        if (load == "1") Load(s);
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre fetch", 460, 520, Start(), Draw, On);
}
