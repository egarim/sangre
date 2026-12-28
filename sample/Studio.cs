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
    public bool Project;   // a folder with a .csproj in it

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
    public List<int> Opens = new List<int>();   // what each line starts inside: 0 code, 1 comment, 2 and 3 a long string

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
    public string Folder = "";                 // the full path of the solution
    public List<Node> Nodes = new List<Node>();
    public string Filter = "";
    public List<Doc> Docs = new List<Doc>();
    public int Active = -1;                    // the tab in front: a place in Docs
    public bool ShowBlood;                     // the generated .blood tab is in front
    public List<string> Blood = new List<string>();
    public string Program = "";                // what the last build made
    public int Mark = -1;                      // the line marked in the file in front: an error, or a search hit
    public bool MarkError;
    public int Top;                            // the first line the editor draws; a jump moves it
    public int Caret;                          // the line that is typed in; the others are drawn in colour
    public bool FindOpen;
    public string Find = "";
    public string Replace = "";
    public List<Problem> Found = new List<Problem>();   // Find in Files
    public string Running = "";                // the window program Start left running
    public List<string> Output = new List<string>();
    public List<Problem> Problems = new List<Problem>();
    public List<Problem> Tests = new List<Problem>();   // Test Explorer: Text is the test; File and Line are set when it failed
    public int TestsPassed;
    public int Bottom;                         // 0 = Error List, 1 = Output
    public int Created;
    public int Menu = -1;                      // the open menu: a place in the menu bar, or -1
    public int Dialog;                         // 0 = none, 1 = New Project
    public int Template;                       // 0 = Console App, 1 = Window App, 2 = Class Library
    public string NewName = "MyApp";
    public string Startup = "";                // the project or file Start builds, whatever file is in front; "" = the one in front
    public string Rename = "";                 // what is being typed over (Name) in Properties...
    public string RenameFor = "";              // ...and the file it is for
    public string Status = "Ready";
}

enum Msg { Node, Filter, Tab, Close, Edit, New, Save, SaveAll, Build, Run, Bottom, Problem, Menu, CloseAll, Collapse, About, Stop, Test, Find, FindText, FindNext, FindPrev, ReplaceText, ReplaceAll, FindInFiles, Found, Above, Rename, RenameDone, Delete, TestRow, Debug, Startup, Dialog, Template, NewName, Create, Refresh }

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
        if (node.Project) return node.Open ? "▾ ▣" : "▸ ▣";
        if (node.Folder) return node.Open ? "▾" : "▸";
        var ext = Path.GetExtension(node.Path);
        if (ext == ".cs") return "C#";
        if (ext == ".blood") return "B";
        if (ext == ".md") return "M↓";
        if (ext == ".csproj") return "▣";
        return "▫";
    }

    const string Letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ_";
    const string Capitals = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    const string Digits = "0123456789";
    const string Keywords = " abstract as base bool break case catch char class const continue default do double else enum false finally float for foreach if in int interface is long namespace new null object out override private protected public readonly ref return static string struct switch this throw true try using var virtual void when while ";

    static void Plain(List<string> pieces, string line, int from, int to)
    {
        if (from >= to) return;
        pieces.Add("");
        pieces.Add(line.Substring(from, to - from));
    }

    // Where `mark` ends when looked for from `from` on, or -1 when the line ends first.
    static int Close(string line, int from, string mark)
    {
        var i = from;
        while (i + mark.Length <= line.Length)
        {
            if (line.Substring(i, mark.Length) == mark) return i + mark.Length;
            i++;
        }
        return -1;
    }

    // One line of C# as pieces for the editor: kind, text, kind, text... k keyword, t type, s string, c comment, n number.
    // `open` says what the line starts inside: 0 code, 1 a /* */ comment, 2 a """ string, 3 a @" string.
    // Gives back what the next line starts inside.
    static int Scan(string line, int open, List<string> pieces)
    {
        var n = line.Length;
        var i = 0;
        var plain = 0;
        if (open > 0)
        {
            var end = Close(line, 0, open == 1 ? "*/" : open == 2 ? "\"\"\"" : "\"");
            pieces.Add(open == 1 ? "c" : "s");
            if (end < 0)
            {
                pieces.Add(line);
                return open;
            }
            pieces.Add(line.Substring(0, end));
            i = end;
            plain = end;
        }
        var left = 0;
        while (i < n)
        {
            var c = line.Substring(i, 1);
            var j = i + 1;
            var kind = "";
            if (c == "/" && j < n && line.Substring(j, 1) == "/")
            {
                kind = "c";
                j = n;
            }
            else if (c == "/" && j < n && line.Substring(j, 1) == "*")
            {
                kind = "c";
                j = Close(line, i + 2, "*/");
                if (j < 0) { j = n; left = 1; }
            }
            else if (c == "\"" && i + 2 < n && line.Substring(i, 3) == "\"\"\"")
            {
                kind = "s";
                j = Close(line, i + 3, "\"\"\"");
                if (j < 0) { j = n; left = 2; }
            }
            else if (c == "@" && j < n && line.Substring(j, 1) == "\"")
            {
                kind = "s";
                j = Close(line, i + 2, "\"");
                if (j < 0) { j = n; left = 3; }
            }
            else if (c == "\"")
            {
                kind = "s";
                while (j < n && line.Substring(j, 1) != "\"")
                {
                    if (line.Substring(j, 1) == "\\") j++;
                    j++;
                }
                j = j < n ? j + 1 : n;
            }
            else if (Letters.Contains(c))
            {
                while (j < n && (Letters.Contains(line.Substring(j, 1)) || Digits.Contains(line.Substring(j, 1)))) j++;
                if (Keywords.Contains(" " + line.Substring(i, j - i) + " ")) kind = "k";
                else if (Capitals.Contains(c)) kind = "t";
            }
            else if (Digits.Contains(c))
            {
                kind = "n";
                while (j < n && (Digits.Contains(line.Substring(j, 1)) || line.Substring(j, 1) == ".")) j++;
            }
            if (kind != "")
            {
                Plain(pieces, line, plain, i);
                pieces.Add(kind);
                pieces.Add(line.Substring(i, j - i));
                plain = j;
            }
            i = j;
        }
        Plain(pieces, line, plain, n);
        return left;
    }

    static List<string> Pieces(string line, int open)
    {
        var pieces = new List<string>();
        Scan(line, open, pieces);
        return pieces;
    }

    // What each line of the file starts inside, for comments and strings that run over several lines.
    // ponytail: the whole file after every message; from the changed line on when files get long.
    static void Opens(Doc doc)
    {
        doc.Opens.Clear();
        var open = 0;
        var unused = new List<string>();
        foreach (var line in doc.Lines)
        {
            doc.Opens.Add(open);
            unused.Clear();
            open = Scan(line, open, unused);
        }
    }

    // The colour of a row's icon: projects blue, folders yellow, C# green.
    static void Row(View tree, Node node, bool active, bool startup, int at, int depth)
    {
        var name = startup ? node.Name + "   ▶ startup" : node.Name;
        if (node.Project || Path.GetExtension(node.Path) == ".csproj") tree.Item(Tone.Accent, Icon(node), name, active, Msg.Node, at, depth);
        else if (node.Folder) tree.Item(Tone.Warn, Icon(node), name, active, Msg.Node, at, depth);
        else if (Path.GetExtension(node.Path) == ".cs") tree.Item(Tone.Ok, Icon(node), name, active, Msg.Node, at, depth);
        else tree.Item(Tone.Neutral, Icon(node), name, active, Msg.Node, at, depth);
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
            var node = new Node(Clean(dir), depth, true);
            foreach (var file in Directory.GetFiles(dir))
                if (file.EndsWith(".csproj")) node.Project = true;
            nodes.Insert(next, node);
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
        dock.Bar(tools =>
        {
            tools.Tool("＋ Project", Msg.Dialog, 1);
            tools.Tool("＋ Item", Msg.New);
            if (s.Active >= 0) tools.Tool("✕", Msg.Dialog, 2);
            tools.Tool("⊟", Msg.Collapse);
            tools.Tool("↻", Msg.Refresh);
        });
        dock.Field("Search Solution Explorer", s.Filter, Msg.Filter);
        dock.Scroll(tree =>
        {
            var active = s.Active >= 0 ? s.Docs[s.Active].Path : "";
            if (s.Filter != "")
            {
                for (int i = 0; i < s.Nodes.Count; i++)
                    if (!s.Nodes[i].Folder && s.Nodes[i].Name.ToLower().Contains(s.Filter.ToLower()))
                        Row(tree, s.Nodes[i], s.Nodes[i].Path == active, s.Nodes[i].Path == s.Startup, i, 0);
                return;
            }
            tree.Item(Tone.Accent, "▾ ◆", $"Solution '{s.Solution}'", false, Msg.Node, -1, 0);
            var closed = -1;   // the depth of a closed folder whose children are being passed over
            for (int i = 0; i < s.Nodes.Count; i++)
            {
                if (closed >= 0 && s.Nodes[i].Depth > closed) continue;
                closed = s.Nodes[i].Folder && !s.Nodes[i].Open ? s.Nodes[i].Depth : -1;
                Row(tree, s.Nodes[i], s.Nodes[i].Path == active, s.Nodes[i].Path == s.Startup, i, s.Nodes[i].Depth + 1);
            }
        });
    }

    static void Properties(State s, View dock)
    {
        dock.Header("Properties");
        if (s.Active < 0)
        {
            dock.Muted($"   {s.Solution}  Solution Properties");
            dock.Category("▾ Misc");
            dock.Property("(Name)", s.Solution);
            dock.Property("Path", s.Folder);
            dock.Property("Open files", $"{s.Docs.Count}");
            dock.Muted(" ");
            return;
        }
        var doc = s.Docs[s.Active];
        dock.Muted($"   {Path.GetFileName(doc.Path)}  File Properties");
        dock.Category("▾ Advanced");
        dock.Property("Build Action", Language(doc.Path) == "C#" ? "Sangre → Blood" : "None");
        dock.Property("Language", Language(doc.Path));
        dock.Property("Startup", s.Startup == "" ? "The file in front" : s.Startup);
        dock.Category("▾ Misc");
        dock.Property("(Name)", s.RenameFor == doc.Path ? s.Rename : Path.GetFileName(doc.Path), Msg.Rename, Msg.RenameDone);
        dock.Property("Full Path", doc.Path);
        dock.Property("Lines", $"{doc.Lines.Count}");
        dock.Property("Modified", doc.Modified ? "Yes" : "No");
        dock.Muted("   Enter in (Name) renames the file.");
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
        else
        {
            if (s.FindOpen)
                main.Bar(find =>
                {
                    find.Field("Find", s.Find, Msg.FindText);
                    find.Field("Replace with", s.Replace, Msg.ReplaceText);
                    find.Tool("↓ Next", Msg.FindNext);
                    find.Tool("↑ Previous", Msg.FindPrev);
                    find.Tool("Replace All", Msg.ReplaceAll);
                    find.Tool("Find in Files", Msg.FindInFiles);
                    find.Tool("×", Msg.Find);
                });
            main.Scroll(code =>
            {
                if (s.Top > 0) code.Item($"⋯   {s.Top} lines above. Click to show them.", false, Msg.Above, 0);
                if (s.MarkError) code.Editor(s.Docs[s.Active].Lines, Msg.Edit, s.Mark, Tone.Danger, s.Top, s.Caret, Pieces, s.Docs[s.Active].Opens);
                else code.Editor(s.Docs[s.Active].Lines, Msg.Edit, s.Mark, Tone.Accent, s.Top, s.Caret, Pieces, s.Docs[s.Active].Opens);
            });
        }
    }

    static void Bottom(State s, View main)
    {
        main.Bar(tabs =>
        {
            tabs.Tab($"Error List ({s.Problems.Count})", s.Bottom == 0, Msg.Bottom, 0);
            tabs.Tab("Output", s.Bottom == 1, Msg.Bottom, 1);
            tabs.Tab($"Find Results ({s.Found.Count})", s.Bottom == 2, Msg.Bottom, 2);
            tabs.Tab($"Test Explorer ({s.TestsPassed}/{s.Tests.Count})", s.Bottom == 3, Msg.Bottom, 3);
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
        else if (s.Bottom == 2)
        {
            main.Cells(new[] { "", "Text", "File", "Line" }, new[] { 14, 520, 220 }, true);
            main.Scroll(130, rows =>
            {
                for (int i = 0; i < s.Found.Count; i++)
                    rows.Cells(new[] { "→", s.Found[i].Text, s.Found[i].File, s.Found[i].Line }, new[] { 14, 520, 220 }, Msg.Found, i);
            });
        }
        else if (s.Bottom == 3)
        {
            main.Scroll(154, rows =>
            {
                if (s.Tests.Count == 0) rows.Muted("   No tests have run. Test > Run All Tests runs every [Test] method of the project in front.");
                for (int i = 0; i < s.Tests.Count; i++)
                {
                    if (s.Tests[i].Line == "") rows.Item(Tone.Ok, "✔", s.Tests[i].Text, false, Msg.TestRow, i, 0);
                    else rows.Item(Tone.Danger, "✖", s.Tests[i].Text, false, Msg.TestRow, i, 0);
                }
            });
        }
        else main.Scroll(154, o => { foreach (var line in s.Output) o.Code("   " + line); });
    }

    // The lists that drop from the menu bar. Each title of the bar is 54 wide and the first starts at 78.
    static void Menus(State s, View v)
    {
        v.Popup(s.Menu == 0, 78, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("New Project…", "⇧⌘N", Msg.Dialog, 1);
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
            m.MenuItem("Find and Replace", "⌘F", Msg.Find);
            m.MenuItem("Find Next", "⌘G", Msg.FindNext);
            m.MenuItem("Find Previous", "⇧⌘G", Msg.FindPrev);
            m.MenuItem("Find in Files", "⇧⌘F", Msg.FindInFiles);
            m.Divider();
            m.Muted("      Undo, cut, copy and paste work in the line you are in.");
        });
        v.Popup(s.Menu == 2, 186, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("Error List", "", Msg.Bottom, 0);
            m.MenuItem("Output", "", Msg.Bottom, 1);
            m.MenuItem("Find Results", "", Msg.Bottom, 2);
            m.Divider();
            m.MenuItem("Collapse All Folders", "", Msg.Collapse);
        });
        v.Popup(s.Menu == 3, 240, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("Build", "⌘B", Msg.Build);
        });
        v.Popup(s.Menu == 4, 294, 27, 420, Msg.Menu, -1, m =>
        {
            m.MenuItem("Start", "F5", Msg.Run);
            m.MenuItem("Stop", "⇧F5", Msg.Stop);
            m.Divider();
            m.MenuItem("Run to the Marked Line", "⌥F5", Msg.Debug);
            m.MenuItem(s.Startup == "" ? "Set as Startup Project" : $"Clear Startup Project ({s.Startup})", "", Msg.Startup);
            m.Muted("      Mark a line with Find or a click in the Error List; each time the");
            m.Muted("      program reaches it, Output shows the variables there.");
        });
        v.Popup(s.Menu == 5, 348, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("Run All Tests", "⌘T", Msg.Test);
            m.Divider();
            m.Muted("      A test is `[Test] public static void Name()` with Assert.Equal.");
        });
        v.Popup(s.Menu == 6, 402, 27, 250, Msg.Menu, -1, m =>
        {
            m.MenuItem("About Sangre Studio", "", Msg.About);
        });
        v.Popup(s.Dialog == 1, 360, 170, 560, Msg.Dialog, 0, d =>
        {
            d.Header("Create a new project");
            d.Muted("   Each project is a folder with a .csproj: Visual Studio and `dotnet build` open it too.");
            d.Item(Tone.Ok, "C#", "Console App      a program that prints, reads and writes files", s.Template == 0, Msg.Template, 0, 0);
            d.Item(Tone.Ok, "C#", "Window App       a native window: state, messages and a drawing method", s.Template == 1, Msg.Template, 1, 0);
            d.Item(Tone.Ok, "C#", "Class Library     methods other programs call", s.Template == 2, Msg.Template, 2, 0);
            d.Field("Project name", s.NewName, Msg.NewName);
            d.Muted($"   Location: {s.NewName}/{s.NewName}.csproj");
            d.Bar(buttons =>
            {
                buttons.Space();
                buttons.Button("Cancel", Msg.Dialog, 0, Kind.Ghost);
                buttons.Button("Create", Msg.Create);
            });
        });
        v.Popup(s.Dialog == 2 && s.Active >= 0, 420, 220, 440, Msg.Dialog, 0, d =>
        {
            d.Header("Sangre Studio");
            d.Muted($"   '{Path.GetFileName(s.Docs[s.Active].Path)}' will be deleted permanently.");
            d.Bar(buttons =>
            {
                buttons.Space();
                buttons.Button("Cancel", Msg.Dialog, 0, Kind.Ghost);
                buttons.Button("Delete", Msg.Delete);
            });
        });
    }

    static void Draw(State s, View v)
    {
        v.Shortcut("Cmd+N", Msg.New);
        v.Shortcut("Cmd+Shift+N", Msg.Dialog, 1);
        v.Shortcut("Cmd+S", Msg.Save);
        v.Shortcut("Cmd+Shift+S", Msg.SaveAll);
        v.Shortcut("Cmd+W", Msg.Close, -1);
        v.Shortcut("Cmd+B", Msg.Build);
        v.Shortcut("F5", Msg.Run);
        v.Shortcut("Cmd+F", Msg.Find);
        v.Shortcut("Cmd+G", Msg.FindNext);
        v.Shortcut("Cmd+Shift+G", Msg.FindPrev);
        v.Shortcut("Cmd+Shift+F", Msg.FindInFiles);
        v.Shortcut("Cmd+T", Msg.Test);
        v.Shortcut("Shift+F5", Msg.Stop);
        v.Shortcut("Alt+F5", Msg.Debug);
        v.Layers(all =>
        {
            all.Pane(page =>
            {
                page.Menu(new[] { "File", "Edit", "View", "Build", "Debug", "Test", "Help" }, s.Menu, Msg.Menu);
                page.Bar(bar =>
                {
                    bar.Tool("＋ New Project", Msg.Dialog, 1);
                    bar.Tool("New File", Msg.New);
                    bar.Muted(" │ ");
                    bar.Tool("Save", Msg.Save);
                    bar.Tool("Save All", Msg.SaveAll);
                    bar.Muted(" │ ");
                    bar.Tool("⚒ Build", Msg.Build);
                    bar.Tool("▶ Start", Msg.Run, Tone.Ok);
                    if (s.Running != "") bar.Tool("■ Stop", Msg.Stop, Tone.Danger);
                    bar.Muted(" │ ");
                    bar.Tool("✓ Test", Msg.Test);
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

    static void Save(State s, int tab)
    {
        var doc = s.Docs[tab];
        var text = "";
        foreach (var line in doc.Lines) text += line + "\n";
        File.WriteAllText(doc.Path, text);
        doc.Modified = false;
        s.Status = "Saved " + doc.Path;
    }

    static void SaveAll(State s)
    {
        for (int i = 0; i < s.Docs.Count; i++)
            if (s.Docs[i].Modified) Save(s, i);
    }

    // Brings the file to the front, in a new tab if it has none.
    // Opens a file and marks one of its lines (counted from 1), as a click in the Error List or in Find Results does.
    static void Go(State s, string file, string line, bool error)
    {
        if (!File.Exists(file)) return;
        Show(s, file);
        s.Mark = int.Parse(line) - 1;
        s.Top = s.Mark > 8 ? s.Mark - 6 : 0;
        s.Caret = s.Mark;
        s.MarkError = error;
        s.Status = $"{file}  Ln {line}";
    }

    // Find Next and Find Previous: the next line of the file in front that holds the text, going round at the ends.
    static void FindStep(State s, int step)
    {
        if (s.Active < 0 || s.Find == "") return;
        var lines = s.Docs[s.Active].Lines;
        var wanted = s.Find.ToLower();
        var hits = 0;
        foreach (var line in lines)
            if (line.ToLower().Contains(wanted)) hits++;
        if (hits == 0) { s.Mark = -1; s.Status = $"'{s.Find}' was not found"; return; }
        var at = s.Mark;
        for (int tried = 0; tried < lines.Count; tried++)
        {
            at = (at + step + lines.Count) % lines.Count;
            if (lines[at].ToLower().Contains(wanted)) break;
        }
        s.Mark = at;
        s.Top = at > 8 ? at - 6 : 0;
        s.Caret = at;
        s.MarkError = false;
        s.Status = $"Ln {at + 1}  ({hits} lines with '{s.Find}')";
    }

    static void ReplaceAll(State s)
    {
        if (s.Active < 0 || s.Find == "") return;
        var doc = s.Docs[s.Active];
        var changed = 0;
        for (int i = 0; i < doc.Lines.Count; i++)
        {
            if (!doc.Lines[i].Contains(s.Find)) continue;
            doc.Lines[i] = doc.Lines[i].Replace(s.Find, s.Replace);
            changed++;
        }
        if (changed > 0) doc.Modified = true;
        s.Status = $"Replaced in {changed} lines";
    }

    // Find in Files: grep does the walking; build folders and .git are left out.
    static void FindInFiles(State s)
    {
        s.Found.Clear();
        s.Bottom = 2;
        if (s.Find == "") { s.FindOpen = true; s.Status = "Type what to find, then Find in Files"; return; }
        var printed = Shell.Run("/usr/bin/grep", new[] { "-rnIiF", "--exclude-dir=out", "--exclude-dir=.git", "--exclude-dir=bin", "--exclude-dir=obj", s.Find, "." });
        foreach (var line in printed.Split('\n'))
        {
            if (s.Found.Count >= 300 || !line.StartsWith("./")) continue;
            var first = line.IndexOf(":");
            var rest = line.Substring(first + 1);
            var second = rest.IndexOf(":");
            if (first < 0 || second < 0) continue;
            s.Found.Add(new Problem(line.Substring(2, first - 2), rest.Substring(0, second), rest.Substring(second + 1).Trim()));
        }
        s.Status = $"{s.Found.Count} lines with '{s.Find}'";
    }

    static void Show(State s, string path)
    {
        s.ShowBlood = false;
        s.Mark = -1;
        s.Top = 0;
        s.Caret = 0;
        for (int i = 0; i < s.Docs.Count; i++)
            if (s.Docs[i].Path == path) { s.Active = i; return; }
        var doc = new Doc(path);
        foreach (var line in File.ReadAllLines(path)) doc.Lines.Add(line);
        s.Docs.Add(doc);
        s.Active = s.Docs.Count - 1;
        s.Status = "Ready";
    }

    // Enter in (Name) of the Property Grid: the file in front gets the name that was typed.
    static void RenameFile(State s)
    {
        var from = s.Docs[s.Active].Path;
        if (s.RenameFor != from || s.Rename == "" || s.Rename.IndexOf("/") >= 0) return;
        var to = from.IndexOf("/") < 0 ? s.Rename : $"{Folder(from)}/{s.Rename}";
        if (to == from) return;
        if (File.Exists(to)) { s.Status = $"{to} is there already"; return; }
        if (s.Docs[s.Active].Modified) Save(s, s.Active);
        File.Move(from, to);
        s.Docs[s.Active].Path = to;
        foreach (var node in s.Nodes)
            if (node.Path == from) { node.Path = to; node.Name = s.Rename; }
        s.RenameFor = "";
        s.Status = $"Renamed {from} to {to}";
    }

    // Delete in the Solution Explorer, after the question: the file in front goes, with its tab and its row.
    static void DeleteFile(State s)
    {
        var path = s.Docs[s.Active].Path;
        File.Delete(path);
        s.Docs.RemoveAt(s.Active);
        for (int i = s.Nodes.Count - 1; i >= 0; i--)
            if (s.Nodes[i].Path == path) s.Nodes.RemoveAt(i);
        s.Active = s.Docs.Count - 1;
        s.Mark = -1;
        s.Top = 0;
        s.Dialog = 0;
        s.Status = $"Deleted {path}";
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
            var file = line.Substring(0, open).Trim();
            if (file.StartsWith("FAILED")) file = file.Substring(6).Trim();
            s.Problems.Add(new Problem(file, place, line.Substring(close + 3)));
        }
    }

    // What Build, Start and Test work on: the file in front, or its whole folder when it lives beside a project file
    // or the folder holds several C# files.
    static string Target(State s)
    {
        if (s.Startup != "") return s.Startup;
        return Project(s.Docs[s.Active].Path);
    }

    // The folder a file is built with: its project, or the file alone.
    static string Project(string path)
    {
        if (path.IndexOf("/") < 0) return path;
        var sources = 0;
        var project = false;
        foreach (var file in Directory.GetFiles(Folder(path)))
        {
            if (file.EndsWith(".csproj")) project = true;
            if (file.EndsWith(".cs")) sources++;
        }
        return project || sources > 1 && Folder(path) != "sample" ? Folder(path) : path;
    }

    // Test > Run All Tests: `sangre test` builds the [Test] methods natively and runs them.
    static void Test(State s)
    {
        SaveAll(s);
        var target = Target(s);
        var printed = Shell.Run(Sangre(), new[] { "test", target, BuildFolder });
        s.Output.Clear();
        s.Output.Add($"Tests started: {target}");
        foreach (var line in printed.Split('\n'))
            if (line != "") s.Output.Add(line);
        ReadProblems(s);
        ReadTests(s);
        var passed = printed.Contains("tests passed");
        s.Bottom = s.Tests.Count > 0 ? 3 : s.Problems.Count > 0 ? 0 : 1;
        s.ShowBlood = false;
        s.Status = !passed ? "Tests did not build" : s.TestsPassed == s.Tests.Count ? "All tests passed" : $"{s.Tests.Count - s.TestsPassed} of {s.Tests.Count} tests failed";
    }

    // "  ok  Calc.Adds" and "  FAILED  file(16): expected 11, got 10  in Calc.Adds" become rows of the Test Explorer.
    static void ReadTests(State s)
    {
        s.Tests.Clear();
        s.TestsPassed = 0;
        foreach (var line in s.Output)
        {
            if (line.StartsWith("  ok  "))
            {
                s.Tests.Add(new Problem("", "", line.Substring(6)));
                s.TestsPassed++;
            }
            var open = line.IndexOf("(");
            var close = line.IndexOf("): ");
            var name = line.IndexOf("  in ");
            if (!line.StartsWith("  FAILED  ") || open < 0 || close < open || name < close) continue;
            s.Tests.Add(new Problem(line.Substring(10, open - 10), line.Substring(open + 1, close - open - 1), line.Substring(name + 5) + "     " + line.Substring(close + 3, name - close - 3)));
        }
    }

    // Debug > Run to the Marked Line: `sangre debug` stops there every time and prints the variables.
    static void Debug(State s)
    {
        if (s.Mark < 0) { s.Status = "Mark a line first: Find, or a click in the Error List"; return; }
        SaveAll(s);
        var target = Target(s);
        var place = $"{Path.GetFileName(s.Docs[s.Active].Path)}:{s.Mark + 1}";
        // ponytail: waits for the program to end, so this is for console programs; a window program needs the debugger kept open.
        var printed = Shell.Run(Sangre(), new[] { "debug", target, BuildFolder, "--break", place });
        s.Output.Clear();
        s.Output.Add($"Debug started: {target}, stopping at {place}");
        foreach (var line in printed.Split('\n'))
            if (line != "") s.Output.Add(line);
        ReadProblems(s);
        s.Bottom = s.Problems.Count > 0 ? 0 : 1;
        s.Status = "Debug run ended";
    }

    // Inside the Sangre repo the translator runs from source; anywhere else it is the installed `sangre` tool.
    static string Sangre() => File.Exists("./sangre.sh") ? "./sangre.sh" : "sangre";

    static void Build(State s)
    {
        SaveAll(s);
        var target = Target(s);
        var printed = Shell.Run(Sangre(), new[] { "build", target, BuildFolder });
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

    static void Refresh(State s)
    {
        s.Nodes.Clear();
        Load(s.Nodes, -1, s.Root, 0);
    }

    // File > New Project: `sangre new` writes the folder, then it opens in the tree with its first file in front.
    static void Create(State s)
    {
        var name = s.NewName.Trim();
        if (name == "" || name.Contains("/") || name.Contains(" ")) { s.Status = "A project name is one word"; return; }
        if (Directory.Exists(name)) { s.Status = $"The folder {name} is already there"; return; }
        var kind = s.Template == 0 ? "console" : s.Template == 1 ? "window" : "library";
        var printed = Shell.Run(Sangre(), new[] { "new", kind, name });
        s.Output.Clear();
        foreach (var line in printed.Split('\n'))
            if (line != "") s.Output.Add(line);
        s.Bottom = 1;
        s.Dialog = 0;
        if (!File.Exists($"{name}/{name}.cs")) { s.Status = "The project was not created"; return; }
        Refresh(s);
        for (int i = 0; i < s.Nodes.Count; i++)
            if (s.Nodes[i].Path == name && !s.Nodes[i].Open)
            {
                Load(s.Nodes, i, name, 1);
                s.Nodes[i].Loaded = true;
                s.Nodes[i].Open = true;
            }
        Show(s, $"{name}/{name}.cs");
        s.Status = $"Created project {name}";
    }

    static void On(ref State s, Msg msg, Value value)
    {
        Handle(ref s, msg, value);
        if (s.Active >= 0) Opens(s.Docs[s.Active]);
    }

    static void Handle(ref State s, Msg msg, Value value)
    {
        // Any choice closes the open menu; a click on a menu title opens that one.
        s.Menu = msg == Msg.Menu ? value.Number : -1;
        if (msg == Msg.Menu) return;
        if (msg == Msg.Node)
        {
            if (value.Number < 0) return;
            if (!s.Nodes[value.Number].Folder) { Show(s, s.Nodes[value.Number].Path); return; }
            if (!s.Nodes[value.Number].Loaded) Load(s.Nodes, value.Number, s.Nodes[value.Number].Path, s.Nodes[value.Number].Depth + 1);
            var folder = s.Nodes[value.Number];   // after Load: it adds rows below this one
            folder.Loaded = true;
            folder.Open = !folder.Open;
        }
        else if (msg == Msg.Filter) s.Filter = value.Text;
        else if (msg == Msg.Tab)
        {
            s.ShowBlood = value.Number == s.Docs.Count;
            if (!s.ShowBlood && s.Active != value.Number) { s.Mark = -1; s.Top = 0; s.Caret = 0; }
            if (!s.ShowBlood) s.Active = value.Number;
        }
        else if (msg == Msg.Close)
        {
            // From the menu or Cmd+W the number is -1: the tab in front.
            var tab = value.Number < 0 ? s.Active : value.Number;
            if (tab < 0) return;
            if (s.Docs[tab].Modified) Save(s, tab);
            s.Docs.RemoveAt(tab);
            s.Mark = -1;
            s.Top = 0;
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
        else if (msg == Msg.Dialog) s.Dialog = value.Number;
        else if (msg == Msg.Rename && s.Active >= 0)
        {
            s.Rename = value.Text;
            s.RenameFor = s.Docs[s.Active].Path;
        }
        else if (msg == Msg.RenameDone && s.Active >= 0) RenameFile(s);
        else if (msg == Msg.Delete && s.Active >= 0) DeleteFile(s);
        else if (msg == Msg.TestRow && s.Tests[value.Number].Line != "") Go(s, s.Tests[value.Number].File, s.Tests[value.Number].Line, true);
        else if (msg == Msg.Template) s.Template = value.Number;
        else if (msg == Msg.NewName) s.NewName = value.Text;
        else if (msg == Msg.Refresh) Refresh(s);
        else if (msg == Msg.Create) Create(s);
        else if (msg == Msg.About)
        {
            s.Output.Clear();
            s.Output.Add("Sangre Studio");
            s.Output.Add("Written in C#, built by Sangre into a native program. No .NET runs here.");
            s.Bottom = 1;
        }
        else if (msg == Msg.Edit)
        {
            var doc = s.Docs[s.Active];
            if (value.Change == 0) doc.Lines[value.Number] = value.Text;
            else if (value.Change == 1) doc.Lines.Insert(value.Number + 1, "");
            else if (value.Change == 2) doc.Lines.RemoveAt(value.Number);
            if (value.Change < 3) doc.Modified = true;
            // the caret follows: the new line after Enter, the line above after a join, the line asked for by a click or an arrow
            s.Caret = value.Change == 1 ? value.Number + 1 : value.Change == 2 ? value.Number - 1 : value.Number;
            if (value.Change == 1 || value.Change == 2) s.Mark = -1;   // the lines moved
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
        else if (msg == Msg.Build && (s.Active >= 0 || s.Startup != "")) Build(s);
        else if (msg == Msg.Startup)
        {
            s.Startup = s.Startup == "" && s.Active >= 0 ? Project(s.Docs[s.Active].Path) : "";
            s.Status = s.Startup == "" ? "Start builds the file in front" : $"Start builds {s.Startup}";
        }
        else if (msg == Msg.Test && s.Active >= 0) Test(s);
        else if (msg == Msg.Debug && s.Active >= 0) Debug(s);
        else if (msg == Msg.Stop && s.Running != "")
        {
            Shell.Run("/usr/bin/pkill", new[] { "-f", s.Running });
            s.Output.Add($"Stopped {s.Running}");
            s.Running = "";
            s.Status = "Ready";
        }
        else if (msg == Msg.Run && (s.Active >= 0 || s.Startup != ""))
        {
            if (s.Running != "") Shell.Run("/usr/bin/pkill", new[] { "-f", s.Running });   // Start again restarts it
            s.Running = "";
            Build(s);
            if (s.Program == "") return;
            s.Output.Add($"> {s.Program}");
            s.Bottom = 1;
            s.ShowBlood = false;
            var window = false;
            foreach (var line in s.Blood)
                if (line.Contains("ui.app.run(")) window = true;
            if (window)
            {
                // A window app runs beside Studio; what it prints goes to a log file.
                Shell.Run("/bin/sh", new[] { "-c", $"{s.Program} > {BuildFolder}/run.log 2>&1 &" });
                s.Output.Add("The window is open. Its output goes to " + BuildFolder + "/run.log");
                s.Running = s.Program;
                s.Status = "Running";
                return;
            }
            // ponytail: Studio waits until a console program ends; one that never ends holds it.
            foreach (var line in Shell.Run(s.Program, new string[0]).Split('\n')) s.Output.Add(line);
            s.Status = "Program ended";
        }
        else if (msg == Msg.Bottom) s.Bottom = value.Number;
        else if (msg == Msg.Problem) Go(s, s.Problems[value.Number].File, s.Problems[value.Number].Line, true);
        else if (msg == Msg.Found) Go(s, s.Found[value.Number].File, s.Found[value.Number].Line, false);
        else if (msg == Msg.Above) s.Top = 0;
        else if (msg == Msg.Find) s.FindOpen = !s.FindOpen;
        else if (msg == Msg.FindText) s.Find = value.Text;
        else if (msg == Msg.ReplaceText) s.Replace = value.Text;
        else if (msg == Msg.FindNext) FindStep(s, 1);
        else if (msg == Msg.FindPrev) FindStep(s, -1);
        else if (msg == Msg.ReplaceAll) ReplaceAll(s);
        else if (msg == Msg.FindInFiles) FindInFiles(s);
    }

    // The folder Studio was started in is the solution. STUDIO_SCRIPT replays clicks before the window appears,
    // for example "node=3;node=5;build": handy for pictures and for trying a change without the mouse.
    static State Start()
    {
        var s = new State();
        s.Folder = Directory.GetCurrentDirectory();
        s.Solution = Path.GetFileName(s.Folder);
        Load(s.Nodes, -1, s.Root, 0);
        var script = Environment.GetEnvironmentVariable("STUDIO_SCRIPT") ?? "";
        foreach (var step in script.Split(';'))
        {
            var parts = step.Split('=');
            var text = parts.Length > 1 ? parts[1] : "";
            var worded = parts[0] == "name" || parts[0] == "rename" || parts[0] == "filter" || parts[0] == "find" || parts[0] == "replace";
            var value = new Value { Number = worded || text == "" ? 0 : int.Parse(text), Text = text };
            if (parts[0] == "node") On(ref s, Msg.Node, value);
            else if (parts[0] == "tab") On(ref s, Msg.Tab, value);
            else if (parts[0] == "close") On(ref s, Msg.Close, value);
            else if (parts[0] == "build") On(ref s, Msg.Build, value);
            else if (parts[0] == "run") On(ref s, Msg.Run, value);
            else if (parts[0] == "bottom") On(ref s, Msg.Bottom, value);
            else if (parts[0] == "problem") On(ref s, Msg.Problem, value);
            else if (parts[0] == "findbar") On(ref s, Msg.Find, value);
            else if (parts[0] == "find") On(ref s, Msg.FindText, value);
            else if (parts[0] == "replace") On(ref s, Msg.ReplaceText, value);
            else if (parts[0] == "next") On(ref s, Msg.FindNext, value);
            else if (parts[0] == "replaceall") On(ref s, Msg.ReplaceAll, value);
            else if (parts[0] == "infiles") On(ref s, Msg.FindInFiles, value);
            else if (parts[0] == "found") On(ref s, Msg.Found, value);
            else if (parts[0] == "menu") On(ref s, Msg.Menu, value);
            else if (parts[0] == "dialog") On(ref s, Msg.Dialog, value);
            else if (parts[0] == "template") On(ref s, Msg.Template, value);
            else if (parts[0] == "name") On(ref s, Msg.NewName, value);
            else if (parts[0] == "create") On(ref s, Msg.Create, value);
            else if (parts[0] == "stop") On(ref s, Msg.Stop, value);
            else if (parts[0] == "new") On(ref s, Msg.New, value);
            else if (parts[0] == "rename") On(ref s, Msg.Rename, value);
            else if (parts[0] == "renamedone") On(ref s, Msg.RenameDone, value);
            else if (parts[0] == "delete") On(ref s, Msg.Delete, value);
            else if (parts[0] == "testrow") On(ref s, Msg.TestRow, value);
            else if (parts[0] == "debug") On(ref s, Msg.Debug, value);
            else if (parts[0] == "startup") On(ref s, Msg.Startup, value);
            else if (parts[0] == "test") On(ref s, Msg.Test, value);
            else if (parts[0] == "filter") On(ref s, Msg.Filter, value);
        }
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre Studio", 1280, 760, Start(), Draw, On, Layout.Edge);
}
