// A small file browser: a list on the left, tabs and scrolling text on the right, a text field that filters.
// `sangre build sample/Browser.cs`, then run out/browser/browser from the repo folder. A window app has no .NET twin.
using System;
using System.Collections.Generic;
using System.IO;
using Sangre;

class State
{
    public List<string> Files = new List<string> { "sample/Hello.cs", "sample/Lists.cs", "sample/Classes.cs", "sample/Words.cs", "sample/Counter.cs", "README.md" };
    public int Picked = -1;
    public int Tab;
    public string Filter = "";
    public List<string> Lines = new List<string>();
}

enum Msg { Open, Tab, Filter }

static class Browser
{
    static int Longest(List<string> lines)
    {
        var longest = 0;
        foreach (var line in lines) longest = Math.Max(longest, line.Length);
        return longest;
    }

    static void Draw(State s, View v)
    {
        v.Split(row =>
        {
            row.Panel(230, side =>
            {
                side.Title("Files");
                side.Field("Filter", s.Filter, Msg.Filter);
                for (int i = 0; i < s.Files.Count; i++)
                {
                    if (!s.Files[i].Contains(s.Filter)) continue;
                    side.Item(s.Files[i], i == s.Picked, Msg.Open, i);
                }
            });
            row.Fill(main =>
            {
                if (s.Picked < 0)
                {
                    main.Title("Sangre browser");
                    main.Muted("Pick a file on the left.");
                }
                else
                {
                    main.Row(top =>
                    {
                        top.Title(s.Files[s.Picked]);
                        top.Space();
                        top.Badge($"{s.Lines.Count} lines", Tone.Accent);
                    });
                    main.Tabs(new[] { "Source", "Facts" }, s.Tab, Msg.Tab);
                    if (s.Tab == 0)
                    {
                        main.Scroll(code =>
                        {
                            foreach (var line in s.Lines) code.Code(line);
                        });
                    }
                    else
                    {
                        main.Card("Facts", "counted when the file was opened", c =>
                        {
                            c.Label($"Lines: {s.Lines.Count}");
                            c.Label($"Longest line: {Longest(s.Lines)} characters");
                        });
                    }
                }
            });
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg == Msg.Tab) s.Tab = value.Number;
        else if (msg == Msg.Filter) s.Filter = value.Text;
        else if (msg == Msg.Open)
        {
            s.Picked = value.Number;
            s.Lines.Clear();
            foreach (var line in File.ReadAllLines(s.Files[s.Picked])) s.Lines.Add(line);
        }
    }

    static void Main() => App.Run<State, Msg>("Sangre browser", 900, 600, new State(), Draw, On);
}
