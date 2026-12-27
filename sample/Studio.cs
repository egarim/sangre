// Sangre Studio: a small IDE in the layout of Visual Studio. Solution Explorer and Properties on the right, files
// as tabs in the middle, Output below. Change a file, press Build, and the Blood that Sangre wrote opens as a tab.
// `sangre build sample/Studio.cs`, then run out/studio/studio from the repo folder. Written in C#, built by Sangre.
using System;
using System.Collections.Generic;
using System.IO;
using Sangre;

class State
{
    public List<string> Files = new List<string>();   // the solution's files
    public List<int> Open = new List<int>();          // which of them have a tab, in tab order
    public int Active = -1;                           // the tab in front: a place in Open
    public bool ShowBlood;                            // the generated .blood tab is in front
    public List<string> Source = new List<string>();
    public List<string> Blood = new List<string>();
    public List<string> Output = new List<string>();
    public bool Expanded;
    public bool Built;
    public bool Modified;
    public string Status = "Ready";
}

enum Msg { Solution, Open, Tab, Edit, Save, Build }

static class Studio
{
    const string Folder = "sample";
    const string BuildFolder = "out/studio-build";

    static string Name(string path) => path.Replace(Folder + "/", "");

    static void SolutionExplorer(State s, View dock)
    {
        dock.Header("Solution Explorer");
        dock.Scroll(tree =>
        {
            tree.Item((s.Expanded ? "▾ " : "▸ ") + $"Solution '{Folder}'", false, Msg.Solution, 0, 0);
            if (s.Expanded)
            {
                tree.Item("▾ " + Folder, false, Msg.Solution, 0, 1);
                for (int i = 0; i < s.Files.Count; i++)
                    tree.Item("C#  " + Name(s.Files[i]), s.Active >= 0 && s.Open[s.Active] == i, Msg.Open, i, 2);
            }
        });
    }

    static void Properties(State s, View dock)
    {
        dock.Header("Properties");
        if (s.Active < 0)
        {
            dock.Property("(Name)", Folder);
            dock.Property("Files", $"{s.Files.Count}");
            return;
        }
        var path = s.Files[s.Open[s.Active]];
        dock.Property("File Name", Name(path));
        dock.Property("Full Path", path);
        dock.Property("Language", "C#");
        dock.Property("Build Action", "Sangre → Blood");
        dock.Property("Lines", $"{s.Source.Count}");
        dock.Property("Modified", s.Modified ? "Yes" : "No");
        dock.Property("Built", s.Built ? "Yes" : "No");
    }

    static void Documents(State s, View main)
    {
        main.Bar(tabs =>
        {
            for (int i = 0; i < s.Open.Count; i++)
            {
                var title = Name(s.Files[s.Open[i]]) + (i == s.Active && s.Modified ? " ●" : "");
                tabs.Tab(title, i == s.Active && !s.ShowBlood, Msg.Tab, i);
            }
            if (s.Built) tabs.Tab("lib.blood  (generated)", s.ShowBlood, Msg.Tab, s.Open.Count);
        });
        if (s.Active < 0) main.Scroll(empty => { empty.Muted("  Open the solution on the right, then pick a file."); });
        else if (s.ShowBlood) main.Scroll(code => { foreach (var line in s.Blood) code.Code(line); });
        else main.Scroll(code => { code.Editor(s.Source, Msg.Edit); });
        main.Header("Output");
        main.Scroll(120, o => { foreach (var line in s.Output) o.Code(line); });
    }

    static void Draw(State s, View v)
    {
        v.Bar(bar =>
        {
            bar.Label("Sangre Studio");
            bar.Space();
            if (s.Modified) bar.Button("Save", Msg.Save, Kind.Secondary);
            if (s.Active >= 0) bar.Button("▶ Build", Msg.Build);
        });
        v.Split(Layout.Edge, row =>
        {
            row.Pane(main => { Documents(s, main); });
            row.Dock(300, dock =>
            {
                SolutionExplorer(s, dock);
                Properties(s, dock);
            });
        });
        v.Status(s.Status);
    }

    static void Save(State s)
    {
        var text = "";
        foreach (var line in s.Source) text += line + "\n";
        File.WriteAllText(s.Files[s.Open[s.Active]], text);
        s.Modified = false;
        s.Status = "Saved " + s.Files[s.Open[s.Active]];
    }

    // Brings a tab to the front: saves the one that was there, then reads the new file.
    static void Show(State s, int tab)
    {
        if (s.Modified) Save(s);
        s.Active = tab;
        s.ShowBlood = false;
        s.Built = false;
        s.Source.Clear();
        s.Blood.Clear();
        foreach (var line in File.ReadAllLines(s.Files[s.Open[tab]])) s.Source.Add(line);
        s.Status = "Ready";
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg == Msg.Solution)
        {
            if (s.Files.Count == 0)
                foreach (var file in Directory.GetFiles(Folder))
                    if (file.EndsWith(".cs")) s.Files.Add(file);
            s.Expanded = !s.Expanded;
        }
        else if (msg == Msg.Open)
        {
            var tab = s.Open.IndexOf(value.Number);
            if (tab < 0)
            {
                s.Open.Add(value.Number);
                tab = s.Open.Count - 1;
            }
            Show(s, tab);
        }
        else if (msg == Msg.Tab)
        {
            if (value.Number == s.Open.Count) s.ShowBlood = true;
            else if (value.Number == s.Active) s.ShowBlood = false;
            else Show(s, value.Number);
        }
        else if (msg == Msg.Edit)
        {
            if (value.Change == 0) s.Source[value.Number] = value.Text;
            else if (value.Change == 1) s.Source.Insert(value.Number + 1, "");
            else if (value.Change == 2) s.Source.RemoveAt(value.Number);
            if (value.Change < 3) s.Modified = true;
        }
        else if (msg == Msg.Save) Save(s);
        else if (msg == Msg.Build)
        {
            if (s.Modified) Save(s);
            // ponytail: found by its place in the repo; the installed `sangre` tool once this leaves the samples.
            var printed = Shell.Run("./sangre.sh", new[] { "build", s.Files[s.Open[s.Active]], BuildFolder });
            s.Output.Clear();
            foreach (var line in printed.Split('\n')) s.Output.Add(line);
            s.Blood.Clear();
            s.Built = printed.Contains("ok: built");
            if (s.Built)
                foreach (var line in File.ReadAllLines(BuildFolder + "/lib.blood")) s.Blood.Add(line);
            s.ShowBlood = s.Built;
            s.Status = s.Built ? "Build succeeded" : "Build failed";
        }
    }

    // The solution is open when the window appears. STUDIO_SCRIPT replays clicks before that, for example
    // "open=7;build;tab=0": handy for pictures and for trying a change without the mouse.
    static State Start()
    {
        var s = new State();
        On(ref s, Msg.Solution, new Value());
        var script = Environment.GetEnvironmentVariable("STUDIO_SCRIPT") ?? "";
        foreach (var step in script.Split(';'))
        {
            var parts = step.Split('=');
            var value = new Value { Number = parts.Length > 1 ? int.Parse(parts[1]) : 0 };
            if (parts[0] == "open") On(ref s, Msg.Open, value);
            else if (parts[0] == "tab") On(ref s, Msg.Tab, value);
            else if (parts[0] == "build") On(ref s, Msg.Build, value);
            else if (parts[0] == "newline") On(ref s, Msg.Edit, new Value { Number = value.Number, Change = 1 });
        }
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre Studio", 1280, 760, Start(), Draw, On, Layout.Edge);
}
