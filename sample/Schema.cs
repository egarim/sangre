// A form drawn from a JSON Schema: nothing here knows the fields. `sangre build sample/Schema.cs`, then run out/schema/schema.
// Change the schema text and the form changes. The same text could come from a server with Http.Get.
using System;
using System.Collections.Generic;
using Sangre;

class State
{
    public string Schema = "";
    public List<string> Keys = new List<string>();
    public List<string> Values = new List<string>();   // what was typed or chosen, as text; "true" for a ticked box
    public int Open = -1;                               // the dropdown that is open
    public string Problem = "";
    public string Saved = "";
}

enum Msg { Typed, Ticked, Toggle, Picked, Save }

static class Schema
{
    const string Customer = "{ \"title\": \"Customer\", \"required\": [\"name\", \"email\"], \"properties\": {"
        + " \"name\": { \"type\": \"string\", \"title\": \"Full name\" },"
        + " \"email\": { \"type\": \"string\", \"title\": \"E-mail\" },"
        + " \"country\": { \"type\": \"string\", \"title\": \"Country\", \"enum\": [\"El Salvador\", \"Guatemala\", \"Honduras\", \"Costa Rica\", \"Panama\"] },"
        + " \"plan\": { \"type\": \"string\", \"title\": \"Plan\", \"enum\": [\"Free\", \"Team\", \"Enterprise\"] },"
        + " \"seats\": { \"type\": \"integer\", \"title\": \"Seats\" },"
        + " \"newsletter\": { \"type\": \"boolean\", \"title\": \"Send the newsletter\" } } }";

    static string[] Options(State s, string key)
    {
        var options = new string[Json.Count(s.Schema, $"properties.{key}.enum")];
        for (var i = 0; i < options.Length; i++) options[i] = Json.Text(s.Schema, $"properties.{key}.enum.{i}");
        return options;
    }

    static int Place(string[] options, string value)
    {
        for (var i = 0; i < options.Length; i++)
            if (options[i] == value) return i;
        return -1;
    }

    static bool Required(State s, string key)
    {
        for (var i = 0; i < Json.Count(s.Schema, "required"); i++)
            if (Json.Text(s.Schema, $"required.{i}") == key) return true;
        return false;
    }

    static bool Whole(string text)
    {
        try
        {
            int.Parse(text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    // The first thing wrong with what was typed, or "".
    static string Check(State s)
    {
        for (var i = 0; i < s.Keys.Count; i++)
        {
            var title = Json.Text(s.Schema, $"properties.{s.Keys[i]}.title");
            if (s.Values[i] == "" && Required(s, s.Keys[i])) return $"{title} is needed.";
            if (s.Values[i] != "" && Json.Text(s.Schema, $"properties.{s.Keys[i]}.type") == "integer" && !Whole(s.Values[i])) return $"{title} must be a whole number.";
        }
        return "";
    }

    // What the form holds, as the JSON a server would get.
    static string Document(State s)
    {
        var json = "{";
        for (var i = 0; i < s.Keys.Count; i++)
        {
            var type = Json.Text(s.Schema, $"properties.{s.Keys[i]}.type");
            var value = type == "boolean" ? (s.Values[i] == "true" ? "true" : "false")
                : type == "integer" ? (s.Values[i] == "" ? "null" : s.Values[i])
                : Json.Quote(s.Values[i]);
            json += (i > 0 ? "," : "") + $"\n  {Json.Quote(s.Keys[i])}: {value}";
        }
        return json + "\n}";
    }

    static void Draw(State s, View v)
    {
        v.Page(page =>
        {
            page.Row(r =>
            {
                r.Title(Json.Text(s.Schema, "title"));
                r.Space();
                r.Badge($"{s.Keys.Count} fields from the schema", Tone.Accent);
            });
            page.Split(sp =>
            {
                sp.Panel(340, panel => panel.Scroll(f =>
                {
                    for (var i = 0; i < s.Keys.Count; i++)
                    {
                        var key = s.Keys[i];
                        var title = Json.Text(s.Schema, $"properties.{key}.title") + (Required(s, key) ? " *" : "");
                        if (Json.Text(s.Schema, $"properties.{key}.type") == "boolean") f.Checkbox(title, s.Values[i] == "true", Msg.Ticked, i);
                        else if (Json.Has(s.Schema, $"properties.{key}.enum"))
                        {
                            var options = Options(s, key);
                            f.Select(title, options, Place(options, s.Values[i]), s.Open == i, Msg.Toggle, Msg.Picked, i);
                        }
                        else f.Field(title, s.Values[i], Msg.Typed, i);
                    }
                    f.Button("Save", Msg.Save);
                    if (s.Problem != "") f.Callout(Tone.Warn, "Not saved", s.Problem);
                    else if (s.Saved != "") f.Callout(Tone.Ok, "Saved", "The document is at the right.");
                }));
                sp.Fill(g =>
                {
                    // A table whose columns come from the schema: the texts and widths are worked out, not written in place.
                    var (titles, cells, widths) = (new string[s.Keys.Count], new string[s.Keys.Count], new int[s.Keys.Count]);
                    for (var i = 0; i < s.Keys.Count; i++)
                    {
                        titles[i] = Json.Text(s.Schema, $"properties.{s.Keys[i]}.title");
                        cells[i] = s.Values[i];
                        widths[i] = 68;
                    }
                    g.Cells(titles, widths, true);
                    g.Cells(cells, widths);
                    g.Muted("The document");
                    foreach (var line in (s.Saved == "" ? Document(s) : s.Saved).Split('\n')) g.Code(line);
                });
            });
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg != Msg.Save) s.Saved = "";
        switch (msg)
        {
            case Msg.Typed: s.Values[value.Number] = value.Text; break;
            case Msg.Ticked: s.Values[value.Number] = s.Values[value.Number] == "true" ? "" : "true"; break;
            case Msg.Toggle: s.Open = s.Open == value.Number ? -1 : value.Number; break;
            case Msg.Picked:
                s.Values[value.Change] = Options(s, s.Keys[value.Change])[value.Number];
                s.Open = -1;
                break;
            case Msg.Save:
                s.Problem = Check(s);
                s.Saved = s.Problem == "" ? Document(s) : "";
                break;
        }
    }

    // SCHEMA_SHOW=filled fills the form, =bad leaves a mistake in it, for a picture without a click.
    static State Start()
    {
        var s = new State();
        s.Schema = Customer;
        foreach (var key in Json.Keys(s.Schema, "properties"))
        {
            s.Keys.Add(key);
            s.Values.Add("");
        }
        var show = Environment.GetEnvironmentVariable("SCHEMA_SHOW") ?? "";
        if (show != "")
        {
            s.Values[0] = "Ana López";
            s.Values[1] = show == "bad" ? "" : "ana@example.com";
            s.Values[2] = "El Salvador";
            s.Values[3] = "Team";
            s.Values[4] = "12";
            s.Values[5] = "true";
            s.Problem = Check(s);
            s.Saved = s.Problem == "" ? Document(s) : "";
        }
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre form from a schema", 860, 560, Start(), Draw, On, Layout.Edge);
}
