// A window with shared objects: the person picked on the left is the same object as the one in the list.
// `sangre build sample/Team.cs`, then run out/team/team.
using System.Collections.Generic;
using Sangre;

class Person
{
    public string Name;
    public int Age;
    public Person? Boss;

    public Person(string name, int age)
    {
        Name = name;
        Age = age;
    }

    public string Label => Boss == null ? $"{Name}, {Age}" : $"{Name}, {Age}, reports to {Boss.Name}";
}

class State
{
    public List<Person> People = new List<Person>();
    public Person? Picked;      // one of People: a second reference to the same object
    public int Birthdays;
}

enum Msg { Pick, Birthday, MakeBoss, Add }

static class Team
{
    static void Draw(State s, View v)
    {
        v.Row(r =>
        {
            r.Title("Team");
            r.Space();
            r.Badge($"{s.People.Count} people", Tone.Accent);
        });
        v.Card("Members", "Click one to pick it", c =>
        {
            for (var i = 0; i < s.People.Count; i++)
                c.Item(s.People[i].Label, s.Picked == s.People[i], Msg.Pick, i);
        });
        if (s.Picked != null)
            v.Card("Picked", "", c =>
            {
                c.Hero(s.Picked.Name);
                c.Muted($"{s.Picked.Age} years, {s.Birthdays} birthdays in all");
            });
        v.Row(r =>
        {
            r.Button("Birthday", Msg.Birthday);
            r.Button("Make boss of all", Msg.MakeBoss, Kind.Secondary);
            r.Space();
            r.Button("Add", Msg.Add, Kind.Secondary);
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        if (msg == Msg.Pick) s.Picked = s.People[value.Number];
        else if (msg == Msg.Add) s.People.Add(new Person($"Person {s.People.Count + 1}", 20));
        else if (s.Picked != null)
        {
            if (msg == Msg.Birthday)
            {
                s.Picked.Age++;     // the row in the list shows it too: it is the same object
                s.Birthdays++;
            }
            else if (msg == Msg.MakeBoss)
            {
                foreach (var p in s.People) p.Boss = p == s.Picked ? null : s.Picked;
            }
        }
    }

    // What the window opens with. A few clicks are played here, so a picture of the first frame shows them.
    static State Start()
    {
        var s = new State();
        s.People.Add(new Person("Ana", 34));
        s.People.Add(new Person("Beto", 15));
        s.People.Add(new Person("Carla", 52));
        var pick = new Value { Number = 2 };
        On(ref s, Msg.Pick, pick);
        On(ref s, Msg.Birthday, pick);
        On(ref s, Msg.MakeBoss, pick);
        On(ref s, Msg.Add, pick);
        return s;
    }

    static void Main() => App.Run<State, Msg>("Sangre team", 480, 560, Start(), Draw, On);
}
