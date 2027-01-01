// A data form and a grid you can sort and page. `sangre build sample/Form.cs`, then run out/form/form.
using System;
using System.Collections.Generic;
using Sangre;

class Person
{
    public string Name = "";
    public string Country = "";
    public string Plan = "";
    public int Seats;
}

class State
{
    public List<Person> People = new List<Person>();
    public string Name = "";
    public string Word = "";                // a password: the field shows stars
    public string Notes = "";
    public int Country = -1;
    public bool CountryOpen;
    public int Plan;
    public int Size = 1;
    public int Seats = 5;
    public bool News = true;
    public bool Saved;
    public bool Asking;
    public int SortBy;
    public bool Down;
    public int Page;
}

enum Msg { Name, Word, Notes, CountryToggle, Country, Plan, Size, Seats, News, Save, Closed, Sort, Prev, Next, Clear, ClearYes }

static class Form
{
    const int PageSize = 5;
    static string[] Countries() => new[] { "El Salvador", "Guatemala", "Honduras", "Costa Rica", "Panama" };
    static string[] Plans() => new[] { "Free", "Team", "Enterprise" };
    static string[] Sizes() => new[] { "Small", "Medium", "Large" };

    static void Add(State s, string name, string country, string plan, int seats)
    {
        var p = new Person();
        p.Name = name;
        p.Country = country;
        p.Plan = plan;
        p.Seats = seats;
        s.People.Add(p);
    }

    static void Save(State s)
    {
        Add(s, s.Name, s.Country < 0 ? "" : Countries()[s.Country], Plans()[s.Plan], s.Seats);
        s.Name = "";
        s.Notes = "";
        s.Saved = true;
        s.Page = Pages(s) - 1;
    }

    static string Key(Person p, int by) => by == 0 ? p.Name : by == 1 ? p.Country : by == 2 ? p.Plan : $"{1000000 + p.Seats}";

    // ponytail: insertion sort on a copy; fine for a page of people, a real grid would ask the server to sort.
    static List<Person> Sorted(State s)
    {
        var rows = new List<Person>();
        foreach (var p in s.People)
        {
            var at = rows.Count;
            while (at > 0 && (string.CompareOrdinal(Key(rows[at - 1], s.SortBy), Key(p, s.SortBy)) > 0) != s.Down) at--;
            rows.Insert(at, p);
        }
        return rows;
    }

    static int Pages(State s) => Math.Max(1, (s.People.Count + PageSize - 1) / PageSize);

    static string Head(State s, string text, int column) => s.SortBy != column ? text : text + (s.Down ? " ▼" : " ▲");

    static void Draw(State s, View v)
    {
        // Layers: the page first, then the dialog over it.
        v.Layers(l =>
        {
            l.Page(page =>
            {
                page.Row(r =>
                {
                    r.Title("Customers");
                    r.Space();
                    r.Badge($"{s.People.Count} saved", Tone.Accent);
                });
                page.Split(sp =>
                {
                    sp.Panel(330, panel => panel.Scroll(f =>
                    {
                        f.Field("Name", s.Name, Msg.Name);
                        f.Secret("Password", s.Word, Msg.Word);
                        f.Select("Country", Countries(), s.Country, s.CountryOpen, Msg.CountryToggle, Msg.Country);
                        f.Muted("Plan");
                        f.Radio(Plans(), s.Plan, Msg.Plan);
                        f.Muted("Company size");
                        f.Segments(Sizes(), s.Size, 300, Msg.Size);
                        f.Muted($"Seats: {s.Seats}");
                        f.Slider("Seats", s.Seats, 1, 50, Msg.Seats);
                        f.Area("Notes", s.Notes, 70, Msg.Notes);
                        f.Checkbox("Send the newsletter", s.News, Msg.News);
                        f.Row(r =>
                        {
                            r.Button("Save", Msg.Save);
                            r.Button("Clear all", Msg.Clear, Kind.Danger);
                        });
                        if (s.Saved) f.Callout(Tone.Ok, "Saved", "The customer is in the grid.");
                        else if (s.Name == "") f.Callout(Tone.Neutral, "A name is needed", "Type one, then press Save.");
                    }));
                    sp.Fill(g =>
                    {
                        g.Cells(new[] { Head(s, "Name", 0), Head(s, "Country", 1), Head(s, "Plan", 2), Head(s, "Seats", 3) }, new[] { 150, 120, 100 }, true, Msg.Sort, 0);
                        var rows = Sorted(s);
                        for (var i = s.Page * PageSize; i < rows.Count && i < (s.Page + 1) * PageSize; i++)
                        {
                            var p = rows[i];
                            g.Cells(new[] { p.Name, p.Country, p.Plan, $"{p.Seats}" }, new[] { 150, 120, 100 });
                        }
                        g.Space();
                        g.Row(r =>
                        {
                            r.Button("‹", Msg.Prev, Kind.Secondary);
                            r.Muted($"Page {s.Page + 1} of {Pages(s)}");
                            r.Button("›", Msg.Next, Kind.Secondary);
                        });
                    });
                });
            });
            l.Dialog(s.Asking, "Remove every customer?", Msg.Closed, d =>
            {
                d.Label("This empties the grid.");
                d.Row(r =>
                {
                    r.Button("Remove", Msg.ClearYes, Kind.Danger);
                    r.Button("Keep", Msg.Closed, Kind.Secondary);
                });
            });
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg != Msg.Save) s.Saved = false;
        switch (msg)
        {
            case Msg.Name: s.Name = value.Text; break;
            case Msg.Word: s.Word = value.Text; break;
            case Msg.Notes: s.Notes = value.Text; break;
            case Msg.CountryToggle: s.CountryOpen = !s.CountryOpen; break;
            case Msg.Country:
                s.Country = value.Number;
                s.CountryOpen = false;
                break;
            case Msg.Plan: s.Plan = value.Number; break;
            case Msg.Size: s.Size = value.Number; break;
            case Msg.Seats: s.Seats = value.Number; break;
            case Msg.News: s.News = !s.News; break;
            case Msg.Save:
                if (s.Name != "") Save(s);
                break;
            case Msg.Sort:
                // ponytail: one message for the whole header row, so a click moves to the next column, then turns the order.
                if (s.Down) s.SortBy = (s.SortBy + 1) % 4;
                s.Down = !s.Down;
                break;
            case Msg.Prev: if (s.Page > 0) s.Page--; break;
            case Msg.Next: if (s.Page < Pages(s) - 1) s.Page++; break;
            case Msg.Clear: s.Asking = true; break;
            case Msg.Closed: s.Asking = false; break;
            case Msg.ClearYes:
                s.People.Clear();
                s.Page = 0;
                s.Asking = false;
                break;
        }
    }

    // FORM_SHOW=dialog or =select opens that part before the window shows, for a picture without a click.
    static State Start()
    {
        var s = new State();
        Add(s, "Ana López", "El Salvador", "Team", 12);
        Add(s, "Bruno Díaz", "Panama", "Free", 3);
        Add(s, "Carla Ruiz", "Costa Rica", "Enterprise", 40);
        Add(s, "Diego Mora", "Guatemala", "Team", 8);
        Add(s, "Elena Paz", "Honduras", "Free", 1);
        Add(s, "Fabio Cruz", "El Salvador", "Team", 21);
        var show = Environment.GetEnvironmentVariable("FORM_SHOW") ?? "";
        s.Asking = show == "dialog";
        s.CountryOpen = show == "select";
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre form", 900, 640, Start(), Draw, On, Layout.Edge);
}
