// Every control Sangre has, in one window, each under the C# that draws it.
// `sangre app sample/Gallery.cs out --name Gallery`, then open out/Gallery.app. The pictures in docs/CONTROLS.md come from it.
using System;
using System.Collections.Generic;
using Sangre;

class State
{
    public int Page;
    public int Menu = -1;
    public int Clicks;
    public bool Lights = true;
    public string Name = "Ada";
    public int Tab;
    public int Fruit = 1;
    public int Row = -1;
    public int Node = 2;
    public int Level = 4;       // tenths of the progress bar
    public string Last = "Nothing yet. Click something.";
    public string Title = "Gallery";
    public List<string> Lines = new List<string> { "Type here.", "Enter adds a line.", "Backspace on an empty line removes it." };
}

enum Msg { Page, Menu, Click, Danger, Lights, Name, Tab, Fruit, Row, Node, More, Less, Edit, Tool, Typed, Entered, Next, About }

static class Gallery
{
    static string[] Pages() => new[] { "Text", "Buttons and input", "Lists and tables", "Layout", "Tool windows", "Menus and keys", "Editor" };
    static string[] Fruits() => new[] { "Apple", "Blood orange", "Cherry", "Date" };

    static void Text(View v)
    {
        v.Card("Title, Label, Muted", "v.Title(text)   v.Label(text)   v.Muted(text)", c =>
        {
            c.Title("A heading");
            c.Label("A line of text.");
            c.Muted("Small, quiet text for what matters less.");
        });
        v.Card("Hero", "v.Hero(text)", c => c.Hero("1,739.70"));
        v.Card("Badge", "v.Badge(text, Tone.Ok)", c => c.Row(r =>
        {
            r.Badge("Neutral", Tone.Neutral);
            r.Badge("Accent", Tone.Accent);
            r.Badge("Ok", Tone.Ok);
            r.Badge("Warn", Tone.Warn);
            r.Badge("Danger", Tone.Danger);
        }));
        v.Card("Code and Divider", "v.Code(text)   v.Divider()", c =>
        {
            c.Code("static void Main() => App.Run<State, Msg>(...);");
            c.Divider();
            c.Code("// a thin line sits above this one");
        });
    }

    static void Input(State s, View v)
    {
        v.Card("Button", "v.Button(label, msg)   v.Button(label, msg, Kind.Danger)", c =>
        {
            c.Row(r =>
            {
                r.Button("Primary", Msg.Click);
                r.Button("Secondary", Msg.Click, Kind.Secondary);
                r.Button("Ghost", Msg.Click, Kind.Ghost);
                r.Button("Danger", Msg.Danger, Kind.Danger);
                r.Space();
                r.Badge($"{s.Clicks} clicks", Tone.Accent);
            });
        });
        v.Card("Switch", "v.Switch(label, on, msg)", c =>
        {
            c.Switch("Lights", s.Lights, Msg.Lights);
            c.Muted(s.Lights ? "The lights are on." : "The lights are off.");
        });
        v.Card("Field", "v.Field(label, text, msg)", c =>
        {
            c.Field("Your name", s.Name, Msg.Name);
            c.Label($"Hello, {s.Name}.");
        });
        v.Card("Tabs", "v.Tabs(labels, selected, msg)", c =>
        {
            c.Tabs(new[] { "First", "Second", "Third" }, s.Tab, Msg.Tab);
            c.Label($"Tab {s.Tab + 1} is in front.");
        });
        v.Card("Progress", "v.Progress(value, width)", c => c.Row(r =>
        {
            r.Button("−", Msg.Less, Kind.Secondary);
            r.Progress(s.Level / 10.0, 320);
            r.Button("+", Msg.More, Kind.Secondary);
            r.Label($"{s.Level * 10}%");
        }));
    }

    static void Lists(State s, View v)
    {
        v.Card("Item", "v.Item(label, selected, msg, number)", c =>
        {
            for (var i = 0; i < Fruits().Length; i++) c.Item(Fruits()[i], i == s.Fruit, Msg.Fruit, i);
        });
        v.Card("Tree rows", "v.Item(label, selected, msg, number, indent)   v.Item(Tone.Ok, icon, label, ...)", c =>
        {
            c.Item(Tone.Accent, "▾ ◆", "Solution 'shop'", s.Node == 0, Msg.Node, 0, 0);
            c.Item(Tone.Warn, "▾ ▣", "orders", s.Node == 1, Msg.Node, 1, 1);
            c.Item(Tone.Ok, "C#", "Orders.cs", s.Node == 2, Msg.Node, 2, 2);
            c.Item(Tone.Ok, "C#", "Customer.cs", s.Node == 3, Msg.Node, 3, 2);
            c.Item("README.md", s.Node == 4, Msg.Node, 4, 1);
        });
        v.Card("Cells", "v.Cells(texts, widths, true)   v.Cells(texts, widths, msg, number)", c =>
        {
            c.Cells(new[] { "Customer", "Item", "Total" }, new[] { 160, 160 }, true);
            c.Cells(new[] { "Carla", "Laptop", "1250.00" }, new[] { 160, 160 }, Msg.Row, 0);
            c.Cells(new[] { "Bruno", "Monitor", "310.00" }, new[] { 160, 160 }, Msg.Row, 1);
            c.Cells(new[] { "Ana", "Keyboard", "179.70" }, new[] { 160, 160 }, Msg.Row, 2);
            c.Muted(s.Row < 0 ? "Click a row." : $"Row {s.Row + 1} was clicked.");
        });
    }

    static void Layouts(View v)
    {
        v.Card("Row and Space", "v.Row(r => { ... })   r.Space()", c => c.Row(r =>
        {
            r.Badge("left", Tone.Accent);
            r.Badge("next to it", Tone.Neutral);
            r.Space();
            r.Badge("pushed to the far end", Tone.Ok);
        }));
        v.Card("Column", "v.Column(c => { ... })", c => c.Row(r =>
        {
            r.Column(a =>
            {
                a.Label("one");
                a.Label("under");
                a.Label("the other");
            });
            r.Column(b =>
            {
                b.Label("a second");
                b.Label("column");
            });
        }));
        v.Card("Card", "v.Card(title, subtitle, c => { ... })", c =>
        {
            c.Label("Every box on these pages is a Card. Empty strings leave its header out:");
            c.Card("", "", inner => inner.Muted("a card with no header, inside a card"));
        });
        v.Card("Scroll", "v.Scroll(height, s => { ... })", c => c.Scroll(90, rows =>
        {
            for (var i = 1; i <= 12; i++) rows.Label($"Line {i} of 12");
        }));
        v.Card("Split, Panel, Fill", "v.Split(r => { r.Panel(width, ...); r.Fill(...); })", c =>
            c.Muted("A row as tall as the window: side columns of fixed width, and one that takes the rest. Browser.cs is built this way."));
    }

    static void Tools(State s, View v)
    {
        v.Card("Bar, Tool, Tab", "v.Bar(b => { b.Tool(label, msg); b.Tab(label, selected, msg, number); })", c =>
        {
            c.Bar(b =>
            {
                b.Tool("＋ New", Msg.Tool, 0);
                b.Tool("Save", Msg.Tool, 1);
                b.Tool("▶ Start", Msg.Tool, Tone.Ok);
            });
            c.Bar(b =>
            {
                b.Tab("Orders.cs", s.Tab == 0, Msg.Tab, 0);
                b.Tab("Customer.cs", s.Tab == 1, Msg.Tab, 1);
                b.Tab("README.md", s.Tab == 2, Msg.Tab, 2);
            });
        });
        v.Card("Header, Category, Property", "v.Header(text)   v.Category(text)   v.Property(name, value)", c =>
        {
            c.Header("Properties");
            c.Category("▾ Misc");
            c.Property("(Name)", s.Title, Msg.Typed, Msg.Entered);
            c.Property("Language", "C#");
            c.Category("▾ Advanced");
            c.Property("Build Action", "Sangre → Blood");
            c.Muted("(Name) can be typed over; Enter sends its second message.");
        });
        v.Card("Dock, Pane, Status", "v.Split(Layout.Edge, r => { r.Dock(width, ...); r.Pane(...); })   v.Status(text)", c =>
            c.Muted("This window is made of them: the list at the left is a Dock, this side is a Pane, and the blue strip at the bottom is a Status."));
    }

    static void Menus(State s, View v)
    {
        v.Card("Menu, Popup, MenuItem", "v.Menu(titles, open, msg)   v.Popup(open, left, top, width, close, number, p => { p.MenuItem(text, keys, msg); })", c =>
        {
            c.Label("The File and Help menus at the top of this window are a Menu and two Popups.");
            c.Button(s.Menu == 0 ? "Close the File menu" : "Open the File menu", Msg.Menu, s.Menu == 0 ? -1 : 0, Kind.Secondary);
        });
        v.Card("Layers", "v.Layers(l => { l.Pane(...); l.Popup(...); })", c =>
            c.Muted("Children lie over each other: the page first, then what floats over it."));
        v.Card("Shortcut", "v.Shortcut(\"Cmd+K\", msg)", c =>
        {
            c.Label("Cmd+K counts a click from any page. Cmd+] goes to the next page.");
            c.Badge($"{s.Clicks} clicks", Tone.Accent);
        });
    }

    static void Draw(State s, View v)
    {
        v.Shortcut("Cmd+K", Msg.Click);
        v.Shortcut("Cmd+]", Msg.Next);
        v.Layers(all =>
        {
            all.Pane(page =>
            {
                page.Menu(new[] { "File", "Help" }, s.Menu, Msg.Menu);
                page.Split(Layout.Edge, row =>
                {
                    row.Dock(210, dock =>
                    {
                        dock.Header("Controls");
                        for (var i = 0; i < Pages().Length; i++) dock.Item(Pages()[i], i == s.Page, Msg.Page, i);
                    });
                    row.Pane(main =>
                    {
                        main.Scroll(body =>
                        {
                            if (s.Page == 0) Text(body);
                            else if (s.Page == 1) Input(s, body);
                            else if (s.Page == 2) Lists(s, body);
                            else if (s.Page == 3) Layouts(body);
                            else if (s.Page == 4) Tools(s, body);
                            else if (s.Page == 5) Menus(s, body);
                            else body.Card("Editor", "v.Editor(lines, msg)", c => c.Editor(s.Lines, Msg.Edit));
                        });
                    });
                });
                page.Status($"{Pages()[s.Page]}   ·   last message: {s.Last}");
            });
            all.Popup(s.Menu == 0, 78, 27, 230, Msg.Menu, -1, m =>
            {
                m.MenuItem("Next page", "⌘]", Msg.Next);
                m.MenuItem("Count a click", "⌘K", Msg.Click);
            });
            all.Popup(s.Menu == 1, 132, 27, 230, Msg.Menu, -1, m => m.MenuItem("About this window", "", Msg.About));
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        s.Last = $"Msg.{msg}, number {value.Number}";
        if (msg != Msg.Menu) s.Menu = -1;
        if (msg == Msg.Page) s.Page = value.Number;
        else if (msg == Msg.Menu) s.Menu = value.Number;
        else if (msg == Msg.Next) s.Page = (s.Page + 1) % Pages().Length;
        else if (msg == Msg.Click) s.Clicks++;
        else if (msg == Msg.Danger) s.Clicks = 0;
        else if (msg == Msg.Lights) s.Lights = !s.Lights;
        else if (msg == Msg.Name) s.Name = value.Text;
        else if (msg == Msg.Tab) s.Tab = value.Number;
        else if (msg == Msg.Fruit) s.Fruit = value.Number;
        else if (msg == Msg.Row) s.Row = value.Number;
        else if (msg == Msg.Node) s.Node = value.Number;
        else if (msg == Msg.More) s.Level = Math.Min(10, s.Level + 1);
        else if (msg == Msg.Less) s.Level = Math.Max(0, s.Level - 1);
        else if (msg == Msg.Typed) s.Title = value.Text;
        else if (msg == Msg.About) s.Last = "Gallery.cs: every control, in C#, built by Sangre";
        else if (msg == Msg.Edit)
        {
            if (value.Change == 0) s.Lines[value.Number] = value.Text;
            else if (value.Change == 1) s.Lines.Insert(value.Number + 1, "");
            else if (value.Change == 2 && s.Lines.Count > 1) s.Lines.RemoveAt(value.Number);
        }
    }

    // GALLERY_PAGE picks the page the window opens on (and GALLERY_MENU an open menu), for the pictures in the docs.
    static State Start()
    {
        var s = new State();
        var page = Environment.GetEnvironmentVariable("GALLERY_PAGE") ?? "";
        if (page != "") s.Page = int.Parse(page);
        var menu = Environment.GetEnvironmentVariable("GALLERY_MENU") ?? "";
        if (menu != "") s.Menu = int.Parse(menu);
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre controls", 980, 760, Start(), Draw, On, Layout.Edge);
}
