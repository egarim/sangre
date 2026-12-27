// Sangre Studio, first version: pick a C# file, press Build, read the Blood that Sangre wrote beside it.
// `sangre build sample/Studio.cs`, then run out/studio/studio from the repo folder. Written in C#, built by Sangre.
using System;
using System.Collections.Generic;
using System.IO;
using Sangre;

class State
{
    public List<string> Files = new List<string>();
    public int Picked = -1;
    public List<string> Source = new List<string>();
    public List<string> Blood = new List<string>();
    public List<string> Output = new List<string>();
    public bool Loaded;
    public bool Built;
}

enum Msg { Load, Open, Build }

static class Studio
{
    const string Folder = "sample";
    const string BuildFolder = "out/studio-build";

    static void Explorer(State s, View side)
    {
        side.Muted("SOLUTION EXPLORER");
        if (!s.Loaded) side.Button("Open folder 'sample'", Msg.Load);
        for (int i = 0; i < s.Files.Count; i++) side.Item(s.Files[i].Replace(Folder + "/", ""), i == s.Picked, Msg.Open, i);
    }

    static void Editors(State s, View main)
    {
        main.Split(panes =>
        {
            panes.Fill(left =>
            {
                left.Row(r => { r.Badge("C#", Tone.Accent); r.Muted(s.Files[s.Picked]); });
                left.Scroll(code => { foreach (var line in s.Source) code.Code(line); });
            });
            panes.Fill(right =>
            {
                right.Row(r => { r.Badge("Blood", Tone.Danger); r.Muted(s.Built ? "written by Sangre" : "press Build"); });
                right.Scroll(code => { foreach (var line in s.Blood) code.Code(line); });
            });
        });
    }

    static void Draw(State s, View v)
    {
        v.Row(bar =>
        {
            bar.Title("Sangre Studio");
            bar.Space();
            if (s.Picked >= 0) bar.Button("▶ Build", Msg.Build);
        });
        v.Divider();
        v.Split(row =>
        {
            row.Panel(220, side => { Explorer(s, side); });
            row.Fill(main =>
            {
                if (s.Picked < 0) main.Muted("Open the folder, then pick a file.");
                else Editors(s, main);
                main.Divider();
                main.Muted("OUTPUT");
                main.Scroll(110, o => { foreach (var line in s.Output) o.Code(line); });
            });
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg == Msg.Load)
        {
            foreach (var file in Directory.GetFiles(Folder))
                if (file.EndsWith(".cs")) s.Files.Add(file);
            s.Loaded = true;
        }
        else if (msg == Msg.Open)
        {
            s.Picked = value.Number;
            s.Built = false;
            s.Source.Clear();
            s.Blood.Clear();
            s.Output.Clear();
            foreach (var line in File.ReadAllLines(s.Files[s.Picked])) s.Source.Add(line);
        }
        else if (msg == Msg.Build)
        {
            // ponytail: found by its place in the repo; the installed `sangre` tool once this leaves the samples.
            var printed = Shell.Run("./sangre.sh", new[] { "build", s.Files[s.Picked], BuildFolder });
            s.Output.Clear();
            foreach (var line in printed.Split('\n')) s.Output.Add(line);
            s.Blood.Clear();
            s.Built = File.Exists(BuildFolder + "/lib.blood");
            if (s.Built)
                foreach (var line in File.ReadAllLines(BuildFolder + "/lib.blood")) s.Blood.Add(line);
        }
    }

    static void Main() => App.Run<State, Msg>("Sangre Studio", 1180, 720, new State(), Draw, On);
}
