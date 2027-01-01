// For test.sh: text that tries to command the terminal (clear the screen). Built with --target terminal,
// every one of these must arrive as plain letters, and "before" must still be on the screen.
using Sangre;

struct State { public int Presses; }

enum Msg { Press, Typed }

static class Hazard
{
    static void Draw(State s, View v)
    {
        v.Label("before");
        v.Label("\u001b[2Jlabel");
        v.Badge("\u001b[2Jbadge", Tone.Ok);
        v.Button("\u001b[2Jbutton", Msg.Press);
        v.Checkbox("\u001b[2Jtick", false, Msg.Press);
        v.Field("\u001b[2Jfield", "", Msg.Typed);
        v.Callout(Tone.Warn, "\u001b[2Jnote", "\u001b[2Jtext");
    }

    static void On(ref State s, Msg msg) { s.Presses++; }

    static void Main() => App.Run<State, Msg>("\u001b[2Jtitle", 300, 200, new State(), Draw, On);
}
