// Two text fields, a tick and a button: small enough to drive by keys. The same file is a desktop window
// (`sangre build sample/Greet.cs`), a page (`--target web`) and a terminal screen (`--target terminal`).
using Sangre;

struct State
{
    public string Name;
    public string Word;       // a password: the field shows stars
    public bool Loud;
    public string Said;
}

enum Msg { Name, Word, Loud, Greet }

static class Greet
{
    static void Draw(State s, View v)
    {
        v.Title("Greet");
        v.Field("Name", s.Name, Msg.Name);
        v.Secret("Password", s.Word, Msg.Word);
        v.Checkbox("Loud", s.Loud, Msg.Loud);
        v.Row(r =>
        {
            r.Button("Greet", Msg.Greet);
            r.Space();
            r.Muted($"{s.Word.Length} letters in the password");
        });
        if (s.Said != "") v.Callout(Tone.Ok, s.Said, "Said once the button was pressed.");
    }

    static void On(ref State s, Msg msg, Value value)
    {
        switch (msg)
        {
            case Msg.Name: s.Name = value.Text; break;
            case Msg.Word: s.Word = value.Text; break;
            case Msg.Loud: s.Loud = !s.Loud; break;
            case Msg.Greet: s.Said = s.Name == "" ? "" : s.Loud ? "HELLO, " + s.Name.ToUpper() + "!" : "Hello, " + s.Name + "."; break;
        }
    }

    static void Main() => App.Run<State, Msg>("Sangre greet", 420, 380, new State { Name = "", Word = "", Said = "" }, Draw, On);
}
