using Sangre;

struct State { public int Count; }
enum Msg { Up, Reset }

static class SangreApp
{
    static void Draw(State s, View v)
    {
        v.Title("SangreApp");
        v.Card("", "", c => { c.Hero($"{s.Count}"); });
        v.Row(r =>
        {
            r.Button("+", Msg.Up);
            r.Button("Reset", Msg.Reset, Kind.Danger);
        });
    }

    static void On(ref State s, Msg msg)
    {
        if (msg == Msg.Up) s.Count++;
        else s.Count = 0;
    }

    static void Main() => App.Run<State, Msg>("SangreApp", 360, 300, new State(), Draw, On);
}
