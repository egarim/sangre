// Pictures in a window, and a message that arrives by itself every second.
//   ./sangre.sh build sample/Pictures.cs && ./out/pictures/pictures        (run it from the repo, where sample/media is)
using System;
using Sangre;

enum Msg { Tick, Reset }

struct State
{
    public int Seconds;
}

static class Pictures
{
    static void Draw(State s, View v)
    {
        v.Row(r =>
        {
            r.Avatar("sample/media/face.png", "AO", 48);
            r.Avatar("", "BR", 48);
            r.Avatar("sample/media/no-such-file.png", "??", 48);
            r.Column(c =>
            {
                c.Title("Pictures");
                c.Muted($"Open for {s.Seconds} seconds. The message comes from a timer, not from a click.");
            });
            r.Space();
            r.Button("Reset", Msg.Reset);
        });
        v.Divider();
        v.Image("sample/media/hills.png", 320, 160);
        v.Label("A PNG file, an avatar cut round from another, and initials where there is no picture.");
    }

    static void On(ref State s, Msg msg)
    {
        if (msg == Msg.Tick) s.Seconds++;
        if (msg == Msg.Reset) s.Seconds = 0;
    }

    static void Main() => App.Run<State, Msg>("Sangre pictures", 560, 380, new State(), Draw, On, Layout.Padded, Msg.Tick, 1000);
}
