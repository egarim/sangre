// A native window in plain C#. `sangre build sample/Counter.cs`, then run out/counter/counter.
// State is what the window shows; Msg is what the user can do; Draw and On connect the two.
using Sangre;

struct State
{
    public int Count;
    public int Step;
    public bool Locked;
}

enum Msg { Up, Down, Reset, BiggerStep, ToggleLock }

static class Counter
{
    static string Describe(int n)
    {
        if (n == 0) return "zero";
        string sign = n < 0 ? "negative" : "positive";
        return n % 2 == 0 ? sign + " and even" : sign + " and odd";
    }

    static void Draw(State s, View v)
    {
        v.Row(r =>
        {
            r.Title("Counter");
            r.Space();
            if (s.Locked) r.Badge("locked", Tone.Warn);
            else r.Badge("step " + (s.Step + 1), Tone.Accent);
        });
        v.Card("", "", c =>
        {
            c.Hero($"{s.Count}");
            c.Muted(Describe(s.Count));
        });
        v.Row(r =>
        {
            r.Button("−", Msg.Down, Kind.Secondary);
            r.Button("+", Msg.Up);
            r.Button("Step", Msg.BiggerStep, Kind.Secondary);
            r.Space();
            r.Button("Reset", Msg.Reset, Kind.Danger);
        });
        v.Divider();
        v.Switch("Locked", s.Locked, Msg.ToggleLock);
    }

    static void On(ref State s, Msg msg)
    {
        if (msg == Msg.ToggleLock)
        {
            s.Locked = !s.Locked;
            return;
        }
        if (s.Locked) return;
        switch (msg)
        {
            case Msg.Up: s.Count += s.Step + 1; break;
            case Msg.Down: s.Count -= s.Step + 1; break;
            case Msg.BiggerStep: s.Step = (s.Step + 1) % 5; break;
            case Msg.Reset:
                s.Count = 0;
                s.Step = 0;
                break;
        }
    }

    static void Main() => App.Run<State, Msg>("Sangre counter", 440, 360, new State(), Draw, On);
}
