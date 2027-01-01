// For test.sh: the pieces of a tool window in a terminal (--target terminal): strips, a docked column, a
// property grid, table rows, a list that opens in place and a question over everything. Keys drive it.
using Sangre;

struct State { public int Plan; public bool PlanOpen; public bool Asking; public int Removed; public int Opened; }

enum Msg { Ask, No, Yes, Toggle, Picked, Row }

static class Tools
{
    static string[] Plans() => new[] { "Free", "Team", "\u001b[2JHostile" };

    static void Draw(State s, View v)
    {
        v.Layers(all =>
        {
            all.Pane(page =>
            {
                page.Row(row =>
                {
                    row.Dock(160, side => { side.Header("Places"); side.Label("Customers"); });
                    row.Pane(main =>
                    {
                        main.Header("Customers");
                        main.Bar(bar => { bar.Tool("Remove all", Msg.Ask, Tone.Danger); bar.Muted($"{s.Removed} removed"); });
                        main.Category("Account");
                        main.Property("Opened", $"{s.Opened} times");
                        main.Select("Plan", Plans(), s.Plan, s.PlanOpen, Msg.Toggle, Msg.Picked);
                        main.Cells(new[] { "Name", "Seats" }, new[] { 120 }, true);
                        main.Cells(new[] { "Ana", "3" }, new[] { 120 }, Msg.Row, 7);
                    });
                });
                page.Status("ready");
            });
            all.Dialog(s.Asking, "Remove every customer?", Msg.No, d =>
            {
                d.Label("This cannot be undone.");
                d.Row(b => { b.Button("No", Msg.No, Kind.Secondary); b.Button("Yes", Msg.Yes); });
            });
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg == Msg.Ask) s.Asking = true;
        if (msg == Msg.No) s.Asking = false;
        if (msg == Msg.Yes) { s.Asking = false; s.Removed++; }
        if (msg == Msg.Toggle) s.PlanOpen = !s.PlanOpen;
        if (msg == Msg.Picked) { s.Plan = value.Number; s.PlanOpen = false; }
        if (msg == Msg.Row) s.Opened += value.Number;
    }

    static void Main() => App.Run<State, Msg>("Tools", 700, 400, new State(), Draw, On, Layout.Edge);
}
