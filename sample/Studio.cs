// Sangre Studio: a small IDE in the layout of Visual Studio. Solution Explorer and Properties on the right, files
// as tabs in the middle, Error List and Output below. Change a file, press Build, and the Blood that Sangre wrote
// opens as a tab. `sangre build sample/Studio.cs`, then run out/studio/studio from the folder you want to open.
// Written in C#, built by Sangre.
using System;
using System.Collections.Generic;
using System.IO;
using Sangre;

// One row of the Solution Explorer.
class Node
{
    public string Path;
    public string Name;
    public int Depth;
    public bool Folder;
    public bool Open;      // a folder that shows its children
    public bool Loaded;    // its children are in the list already

    public Node(string path, int depth, bool folder)
    {
        Path = path;
        Name = System.IO.Path.GetFileName(path);
        Depth = depth;
        Folder = folder;
    }
}

// One open file.
class Doc
{
    public string Path;
    public List<string> Lines = new List<string>();
    public bool Modified;

    public Doc(string path) { Path = path; }
}

// One row of the Error List.
class Problem
{
    public string File;
    public string Line;
    public string Text;

    public Problem(string file, string line, string text)
    {
        File = file;
        Line = line;
        Text = text;
    }
}

class State
{
    public string Root = ".";
    public string Solution = "";
    public List<Node> Nodes = new List<Node>();
    public string Filter = "";
    public List<Doc> Docs = new List<Doc>();
    public int Active = -1;                    // the tab in front: a place in Docs
    public bool ShowBlood;                     // the generated .blood tab is in front
    public List<string> Blood = new List<string>();
    public string Program = "";                // what the last build made
    public List<string> Output = new List<string>();
    public List<Problem> Problems = new List<Problem>();
    public int Bottom;                         // 0 = Error List, 1 = Output
    public int Created;
    public int Menu = -1;                      // the open menu: a place in the menu bar, or -1
    public string Status = "Ready";
}

enum Msg { Node, Filter, Tab, Close, Edit, New, Save, SaveAll, Build, Run, Bottom, Problem, Menu, CloseAll, Collapse, About }

static class Studio
{
    const string BuildFolder = "out/studio-build";

    static string Folder(string path) => path.Substring(0, path.LastIndexOf("/"));

    static string Language(string path)
    {
        var ext = Path.GetExtension(path);
        if (ext == ".cs") return "C#";
        if (ext == ".blood") return "Blood";
        if (ext == ".md") return "Markdown";
        if (ext == ".csproj") return "MSBuild project";
        if (ext == ".sh") return "Shell script";
        if (ext == ".json") return "JSON";
        return "Text";
    }

    static string Icon(Node node)
    {
        if (node.Folder) return node.Open ? "▾ " : "▸ ";
        var ext = Path.GetExtension(node.Path);
        if (ext == ".cs") return "C#  ";
        if (ext == ".blood") return "B   ";
        if (ext == ".md") return "M↓  ";
        return "▫   ";
    }

    // Directory.GetFiles(".") gives "./name"; the tree and the tabs show it without the "./".
    static string Clean(string path) => path.StartsWith("./") ? path.Substring(2) : path;

    static bool Skipped(string name) =>
        name.StartsWith(".") || name == "bin" || name == "obj" || name == "out" || name == "node_modules" || name == "artifacts" || name == "pkg";

    // Puts the folders and files of `folder` into the list after place `at`. Folders first, as Visual Studio does.
    static void Load(List<Node> nodes, int at, string folder, int depth)
    {
        var next = at + 1;
        foreach (var dir in Directory.GetDirectories(folder))
        {
            if (Skipped(Path.GetFileName(dir))) continue;
            nodes.Insert(next, new Node(Clean(dir), depth, true));
            next++;
        }
        foreach (var file in Directory.GetFiles(folder))
        {
            if (Skipped(Path.GetFileName(file))) continue;
            nodes.Insert(next, new Node(Clean(file), depth, false));
            next++;
        }
    }

    static void SolutionExplorer(State s, View dock)
    {
        dock.Header("Solution Explorer");
        dock.Field("Search Solution Explorer", s.Filter, Msg.Filter);
        dock.Scroll(tree =>
        {
            var active = s.Active >= 0 ? s.Docs[s.Active].Path : "";
            if (s.Filter != "")
            {
                for (int i = 0; i < s.Nodes.Count; i++)
                    if (!s.Nodes[i].Folder && s.Nodes[i].Name.ToLower().Contains(s.Filter.ToLower()))
                        tree.Item(Icon(s.Nodes[i]) + s.Nodes[i].Name, s.Nodes[i].Path == active, Msg.Node, i, 0);
                return;
            }
            tree.Item($"▾ Solution '{s.Solution}'", false, Msg.Node, -1, 0);
            var closed = -1;   // the depth of a closed folder whose children are being passed over
            for (int i = 0; i < s.Nodes.Count; i++)
            {
                if (closed >= 0 && s.Nodes[i].Depth > closed) continue;
                closed = s.Nodes[i].Folder && !s.Nodes[i].Open ? s.Nodes[i].Depth : -1;
                tree.Item(Icon(s.Nodes[i]) + s.Nodes[i].Name, s.Nodes[i].Path == active, Msg.Node, i, s.Nodes[i].Depth);
            }
        });
    }

    static void Properties(State s, View dock)
    {
        dock.Header("Properties");
        if (s.Active < 0)
        {
            dock.Muted($"  {s.Solution}  Solution Properties");
            dock.Property("(Name)", s.Solution);
            dock.Property("Path", s.Root);
            dock.Property("Open files", $"{s.Docs.Count}");
            return;
        }
        dock.Muted($"  {Path.GetFileName(s.Docs[s.Active].Path)}  File Properties");
        dock.Property("(Name)", Path.GetFileName(s.Docs[s.Active].Path));
        dock.Property("Full Path", s.Docs[s.Active].Path);
        dock.Property("Language", Language(s.Docs[s.Active].Path));
        dock.Property("Build Action", Language(s.Docs[s.Active].Path) == "C#" ? "Sangre → Blood" : "None");
        dock.Property("Lines", $"{s.Docs[s.Active].Lines.Count}");
        dock.Property("Modified", s.Docs[s.Active].Modified ? "Yes" : "No");
    }

    static void Documents(State s, View main)
    {
        main.Bar(tabs =>
        {
            for (int i = 0; i < s.Docs.Count; i++)
            {
                var title = Path.GetFileName(s.Docs[i].Path) + (s.Docs[i].Modified ? " ●" : "");
                tabs.Tab(title, i == s.Active && !s.ShowBlood, Msg.Tab, i);
                tabs.Tab("×", false, Msg.Close, i);
            }
            if (s.Blood.Count > 0) tabs.Tab("lib.blood  (generated)", s.ShowBlood, Msg.Tab, s.Docs.Count);
        });
        if (s.ShowBlood) main.Scroll(code => { foreach (var line in s.Blood) code.Code(line); });
        else if (s.Active < 0) main.Scroll(empty => { empty.Muted("   Pick a file in the Solution Explorer."); });
        else main.Scroll(code => { code.Editor(s.Docs[s.Active].Lines, Msg.Edit); });
    }

    static void Bottom(State s, View main)
    {
        main.Bar(tabs =>
        {
            tabs.Tab($"Error List ({s.Problems.Count})", s.Bottom == 0, Msg.Bottom, 0);
            tabs.Tab("Output", s.Bottom == 1, Msg.Bottom, 1);
        });
        if (s.Bottom == 0)
        {
            main.Cells(new[] { "", "Description", "File", "Line" }, new[] { 14, 520, 220 }, true);
            main.Scroll(130, rows =>
            {
                for (int i = 0; i < s.Problems.Count; i++)
                    rows.Cells(new[] { "✖", s.Problems[i].Text, s.Problems[i].File, s.Problems[i].Line }, new[] { 14, 520, 220 }, Msg.Problem, i);
            });
        }
        else main.Scroll(154, o => { foreach (var line in s.Output) o.Code(line); });
    }

    // The lists that drop from the menu bar. Each title of the bar is 54 wide and the first starts at 78.
    static void Menus(State s, View v)
    {
        v.Popup(s.Menu == 0, 78, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("New File", "⌘N", Msg.New);
            m.Divider();
            m.MenuItem("Save", "⌘S", Msg.Save);
            m.MenuItem("Save All", "⇧⌘S", Msg.SaveAll);
            m.Divider();
            m.MenuItem("Close", "⌘W", Msg.Close, -1);
            m.MenuItem("Close All Documents", "", Msg.CloseAll);
        });
        v.Popup(s.Menu == 1, 132, 27, 250, Msg.Menu, -1, m =>
        {
            m.Muted("      Undo, cut, copy and paste work in the line you are in.");
        });
        v.Popup(s.Menu == 2, 186, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("Error List", "", Msg.Bottom, 0);
            m.MenuItem("Output", "", Msg.Bottom, 1);
            m.Divider();
            m.MenuItem("Collapse All Folders", "", Msg.Collapse);
        });
        v.Popup(s.Menu == 3, 240, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("Build", "⌘B", Msg.Build);
        });
        v.Popup(s.Menu == 4, 294, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("Start", "F5", Msg.Run);
        });
        v.Popup(s.Menu == 5, 348, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("About Sangre Studio", "", Msg.About);
        });
    }

    static void Draw(State s, View v)
    {
        v.Shortcut("Cmd+N", Msg.New);
        v.Shortcut("Cmd+S", Msg.Save);
        v.Shortcut("Cmd+Shift+S", Msg.SaveAll);
        v.Shortcut("Cmd+W", Msg.Close, -1);
        v.Shortcut("Cmd+B", Msg.Build);
        v.Shortcut("F5", Msg.Run);
        v.Layers(all =>
        {
            all.Pane(page =>
            {
                page.Menu(new[] { "File", "Edit", "View", "Build", "Debug", "Help" }, s.Menu, Msg.Menu);
                page.Bar(bar =>
                {
                    bar.Button("New", Msg.New, Kind.Ghost);
                    bar.Button("Save", Msg.Save, Kind.Ghost);
                    bar.Button("Save All", Msg.SaveAll, Kind.Ghost);
                    bar.Muted("  ");
                    bar.Button("Build", Msg.Build, Kind.Secondary);
                    bar.Button("▶ Start", Msg.Run);
                    bar.Space();
                    bar.Muted(s.Solution);
                });
                page.Split(Layout.Edge, row =>
                {
                    row.Pane(main =>
                    {
                        Documents(s, main);
                        Bottom(s, main);
                    });
                    row.Dock(310, dock =>
                    {
                        SolutionExplorer(s, dock);
                        Properties(s, dock);
                    });
                });
                page.Status(s.Status);
            });
            Menus(s, all);
        });
    }

    static void Save(State s, int doc)
    {
        var text = "";
        foreach (var line in s.Docs[doc].Lines) text += line + "\n";
        File.WriteAllText(s.Docs[doc].Path, text);
        s.Docs[doc].Modified = false;
        s.Status = "Saved " + s.Docs[doc].Path;
    }

    static void SaveAll(State s)
    {
        for (int i = 0; i < s.Docs.Count; i++)
            if (s.Docs[i].Modified) Save(s, i);
    }

    // Brings the file to the front, in a new tab if it has none.
    static void Show(State s, string path)
    {
        s.ShowBlood = false;
        for (int i = 0; i < s.Docs.Count; i++)
            if (s.Docs[i].Path == path) { s.Active = i; return; }
        var doc = new Doc(path);
        foreach (var line in File.ReadAllLines(path)) doc.Lines.Add(line);
        s.Docs.Add(doc);
        s.Active = s.Docs.Count - 1;
        s.Status = "Ready";
    }

    // "file(12): message" and "file(12,5): error CS1002: message" become rows of the Error List.
    static void ReadProblems(State s)
    {
        s.Problems.Clear();
        foreach (var line in s.Output)
        {
            var open = line.IndexOf("(");
            var close = line.IndexOf("): ");
            if (open <= 0 || close < open) continue;
            var place = line.Substring(open + 1, close - open - 1);
            if (place.IndexOf(",") > 0) place = place.Substring(0, place.IndexOf(","));
            s.Problems.Add(new Problem(line.Substring(0, open), place, line.Substring(close + 3)));
        }
    }

    static void Build(State s)
    {
        SaveAll(s);
        var path = s.Docs[s.Active].Path;
        // A file that lives beside a project file is built with its whole folder.
        var target = path;
        foreach (var file in Directory.GetFiles(Folder(path)))
            if (file.EndsWith(".csproj") && Folder(path) != s.Root) target = Folder(path);
        // ponytail: found by its place in the repo; the installed `sangre` tool once this leaves the samples.
        var printed = Shell.Run("./sangre.sh", new[] { "build", target, BuildFolder });
        s.Output.Clear();
        s.Output.Add($"Build started: {target}");
        foreach (var line in printed.Split('\n'))
            if (line != "") s.Output.Add(line);
        ReadProblems(s);
        s.Blood.Clear();
        s.Program = "";
        var built = printed.Contains("ok: built");
        if (built)
        {
            foreach (var line in File.ReadAllLines(BuildFolder + "/lib.blood")) s.Blood.Add(line);
            s.Program = printed.Substring(printed.LastIndexOf("-> ") + 3).Trim();
        }
        s.Output.Add(built ? "========== Build: 1 succeeded, 0 failed ==========" : "========== Build: 0 succeeded, 1 failed ==========");
        s.ShowBlood = built;
        s.Bottom = built ? 1 : 0;
        s.Status = built ? "Build succeeded" : "Build failed";
    }

    static void On(ref State s, Msg msg, Value value)
    {
        // Any choice closes the open menu; a click on a menu title opens that one.
        s.Menu = msg == Msg.Menu ? value.Number : -1;
        if (msg == Msg.Menu) return;
        if (msg == Msg.Node)
        {
            if (value.Number < 0) return;
            if (!s.Nodes[value.Number].Folder) { Show(s, s.Nodes[value.Number].Path); return; }
            if (!s.Nodes[value.Number].Loaded)
            {
                Load(s.Nodes, value.Number, s.Nodes[value.Number].Path, s.Nodes[value.Number].Depth + 1);
                s.Nodes[value.Number].Loaded = true;
            }
            s.Nodes[value.Number].Open = !s.Nodes[value.Number].Open;
        }
        else if (msg == Msg.Filter) s.Filter = value.Text;
        else if (msg == Msg.Tab)
        {
            s.ShowBlood = value.Number == s.Docs.Count;
            if (!s.ShowBlood) s.Active = value.Number;
        }
        else if (msg == Msg.Close)
        {
            // From the menu or Cmd+W the number is -1: the tab in front.
            var tab = value.Number < 0 ? s.Active : value.Number;
            if (tab < 0) return;
            if (s.Docs[tab].Modified) Save(s, tab);
            s.Docs.RemoveAt(tab);
            if (s.Active >= tab) s.Active--;
            if (s.Active < 0 && s.Docs.Count > 0) s.Active = 0;
        }
        else if (msg == Msg.CloseAll)
        {
            SaveAll(s);
            s.Docs.Clear();
            s.Active = -1;
            s.ShowBlood = false;
        }
        else if (msg == Msg.Collapse)
        {
            foreach (var node in s.Nodes) node.Open = false;
        }
        else if (msg == Msg.About)
        {
            s.Output.Clear();
            s.Output.Add("Sangre Studio");
            s.Output.Add("Written in C#, built by Sangre into a native program. No .NET runs here.");
            s.Bottom = 1;
        }
        else if (msg == Msg.Edit)
        {
            if (value.Change == 0) s.Docs[s.Active].Lines[value.Number] = value.Text;
            else if (value.Change == 1) s.Docs[s.Active].Lines.Insert(value.Number + 1, "");
            else if (value.Change == 2) s.Docs[s.Active].Lines.RemoveAt(value.Number);
            if (value.Change < 3) s.Docs[s.Active].Modified = true;
        }
        else if (msg == Msg.New)
        {
            var folder = s.Active >= 0 ? Folder(s.Docs[s.Active].Path) : s.Root;
            s.Created++;
            var path = Clean($"{folder}/Program{s.Created}.cs");
            File.WriteAllText(path, "using System;\n\nstatic class Program" + $"{s.Created}" + "\n{\n    static void Main()\n    {\n        Console.WriteLine(\"Hello from Sangre\");\n    }\n}\n");
            s.Nodes.Add(new Node(path, 1, false));
            Show(s, path);
            s.Status = "Created " + path;
        }
        else if (msg == Msg.Save && s.Active >= 0) Save(s, s.Active);
        else if (msg == Msg.SaveAll) SaveAll(s);
        else if (msg == Msg.Build && s.Active >= 0) Build(s);
        else if (msg == Msg.Run && s.Active >= 0)
        {
            Build(s);
            if (s.Program == "") return;
            // ponytail: Studio waits until the program ends; a window app holds it until its window closes.
            s.Output.Add($"> {s.Program}");
            foreach (var line in Shell.Run(s.Program, new string[0]).Split('\n')) s.Output.Add(line);
            s.Bottom = 1;
            s.ShowBlood = false;
            s.Status = "Program ended";
        }
        else if (msg == Msg.Bottom) s.Bottom = value.Number;
        else if (msg == Msg.Problem)
        {
            if (File.Exists(s.Problems[value.Number].File)) Show(s, s.Problems[value.Number].File);
        }
    }

    // The folder Studio was started in is the solution. STUDIO_SCRIPT replays clicks before the window appears,
    // for example "node=3;node=5;build": handy for pictures and for trying a change without the mouse.
    static State Start()
    {
        var s = new State();
        s.Solution = Path.GetFileName(Directory.GetCurrentDirectory());
        Load(s.Nodes, -1, s.Root, 0);
        var script = Environment.GetEnvironmentVariable("STUDIO_SCRIPT") ?? "";
        foreach (var step in script.Split(';'))
        {
            var parts = step.Split('=');
            var value = new Value { Number = parts.Length > 1 ? int.Parse(parts[1]) : 0 };
            if (parts[0] == "node") On(ref s, Msg.Node, value);
            else if (parts[0] == "tab") On(ref s, Msg.Tab, value);
            else if (parts[0] == "close") On(ref s, Msg.Close, value);
            else if (parts[0] == "build") On(ref s, Msg.Build, value);
            else if (parts[0] == "run") On(ref s, Msg.Run, value);
            else if (parts[0] == "bottom") On(ref s, Msg.Bottom, value);
            else if (parts[0] == "menu") On(ref s, Msg.Menu, value);
            else if (parts[0] == "filter") On(ref s, Msg.Filter, new Value { Text = parts[1] });
        }
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre Studio", 1280, 760, Start(), Draw, On, Layout.Edge);
}
