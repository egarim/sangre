// Plaza, a small social network: the window. It talks to sample/plaza-server.
//   ./sangre.sh build sample/plaza && ./out/plaza/plaza            (PLAZA_SERVER says where, default http://127.0.0.1:8790)
// ponytail: requests run inside On, so the window waits while the server answers; fine on one machine or one network.
// ponytail: a picture is named by typing its path; a file dialog is the upgrade. Pictures are kept in ~/Library/Caches/Plaza.
using System;
using System.Collections.Generic;
using System.IO;
using Sangre;

class Post
{
    public int Id;
    public int Author;
    public string Name = "";
    public int Avatar;
    public string Text = "";
    public int Photo;
    public string When = "";
    public int Likes;
    public bool Liked;
}

class Person
{
    public int Id;
    public string Name = "";
    public int Avatar;
    public bool Follows;
}

class State
{
    public string Server = "";
    public string Cache = "";       // the folder pictures are kept in
    public string Token = "";
    public int Me;
    public string MyName = "";
    public int MyAvatar;
    public string Name = "";
    public string Password = "";
    public string Note = "";
    public int Tab;                 // 0 everyone, 1 the people I follow, 2 people
    public string Draft = "";
    public string PhotoPath = "";
    public string AvatarPath = "";
    public List<Post> Posts = new List<Post>();
    public List<Person> People = new List<Person>();
    public List<int> Have = new List<int>();   // pictures already in the cache
}

enum Msg { Name, Password, SignIn, SignUp, SignOut, Tick, Tab, Draft, PhotoPath, Post, Like, Follow, AvatarPath, SetAvatar }

static class Plaza
{
    static string Ask(State s, string method, string path, string body) =>
        Http.Send(method, s.Server + path, new[] { "Authorization", "Bearer " + s.Token }, body);

    static string Picture(string cache, int number) => number == 0 ? "" : $"{cache}/{number}.img";

    static string Initials(string name) => name.Length < 2 ? "?" : name.Substring(0, 2).ToUpper();

    static string Ago(int seconds)
    {
        if (seconds < 60) return "now";
        if (seconds < 3600) return $"{seconds / 60} min";
        if (seconds < 86400) return $"{seconds / 3600} h";
        return $"{seconds / 86400} d";
    }

    // Brings a picture from the server into the cache, once.
    static void Fetch(State s, int number)
    {
        if (number == 0 || s.Have.Contains(number)) return;
        s.Have.Add(number);
        Files.FromBase64(Picture(s.Cache, number), Json.Text(Ask(s, "GET", $"/photos/{number}", ""), "data"));
    }

    static void Refresh(State s)
    {
        if (s.Token == "") return;
        var feed = Ask(s, "GET", s.Tab == 1 ? "/feed?following=1" : "/feed", "");
        if (feed == "") { s.Note = "The server could not be reached."; return; }
        if (Json.Has(feed, "error")) { s.Token = ""; s.Note = Json.Text(feed, "error"); return; }
        var now = (int)Json.Number(feed, "now");
        s.Posts.Clear();
        for (var i = 0; i < Json.Count(feed, "posts"); i++)
        {
            var p = new Post();
            p.Id = (int)Json.Number(feed, $"posts.{i}.id");
            p.Author = (int)Json.Number(feed, $"posts.{i}.author");
            p.Name = Json.Text(feed, $"posts.{i}.name");
            p.Avatar = (int)Json.Number(feed, $"posts.{i}.avatar");
            p.Text = Json.Text(feed, $"posts.{i}.text");
            p.Photo = (int)Json.Number(feed, $"posts.{i}.photo");
            p.When = Ago(now - (int)Json.Number(feed, $"posts.{i}.at"));
            p.Likes = (int)Json.Number(feed, $"posts.{i}.likes");
            p.Liked = Json.Raw(feed, $"posts.{i}.liked") == "true";
            Fetch(s, p.Avatar);
            Fetch(s, p.Photo);
            s.Posts.Add(p);
        }
        var people = Ask(s, "GET", "/people", "");
        s.People.Clear();
        for (var i = 0; i < Json.Count(people, ""); i++)
        {
            var one = new Person();
            one.Id = (int)Json.Number(people, $"{i}.id");
            one.Name = Json.Text(people, $"{i}.name");
            one.Avatar = (int)Json.Number(people, $"{i}.avatar");
            one.Follows = Json.Raw(people, $"{i}.follows") == "true";
            Fetch(s, one.Avatar);
            if (one.Id == s.Me) s.MyAvatar = one.Avatar;
            else s.People.Add(one);
        }
        s.Note = "";
    }

    static void Enter(State s, string path)
    {
        var answer = Http.Post(s.Server + path, $"{{\"name\":{Json.Quote(s.Name)},\"password\":{Json.Quote(s.Password)}}}");
        s.Password = "";
        if (answer == "") { s.Note = "The server could not be reached."; return; }
        if (Json.Has(answer, "error")) { s.Note = Json.Text(answer, "error"); return; }
        s.Token = Json.Text(answer, "token");
        s.Me = (int)Json.Number(answer, "id");
        s.MyName = Json.Text(answer, "name");
        Refresh(s);
    }

    // What a request that changes something answered: its error is shown, anything else refreshes the page.
    static void Done(State s, string answer)
    {
        if (Json.Has(answer, "error")) s.Note = Json.Text(answer, "error");
        else Refresh(s);
    }

    static void Send(State s)
    {
        var photo = s.PhotoPath == "" ? "" : Files.ToBase64(s.PhotoPath);
        if (s.PhotoPath != "" && photo == "") { s.Note = "That picture could not be read."; return; }
        var answer = Ask(s, "POST", "/posts", $"{{\"text\":{Json.Quote(s.Draft)},\"photo\":\"{photo}\"}}");
        if (!Json.Has(answer, "error")) { s.Draft = ""; s.PhotoPath = ""; }
        Done(s, answer);
    }

    static void SetAvatar(State s)
    {
        var photo = Files.ToBase64(s.AvatarPath);
        if (photo == "") { s.Note = "That picture could not be read."; return; }
        s.AvatarPath = "";
        Done(s, Ask(s, "POST", "/me/avatar", $"{{\"photo\":\"{photo}\"}}"));
    }

    static void DrawDoor(State s, View v)
    {
        v.Page(page =>
        {
            page.Space();
            page.Row(r =>
            {
                r.Space();
                r.Panel(360, door =>
                {
                    door.Hero("Plaza");
                    door.Muted("A small social network, written in C# and built by Sangre.");
                    door.Divider();
                    door.Field("Name", s.Name, Msg.Name);
                    door.Field("Password", s.Password, Msg.Password);
                    door.Row(b =>
                    {
                        b.Button("Sign in", Msg.SignIn);
                        b.Button("Create account", Msg.SignUp, Kind.Secondary);
                    });
                    if (s.Note != "") door.Callout(Tone.Warn, "Not yet", s.Note);
                });
                r.Space();
            });
            page.Space();
        });
    }

    static void DrawPost(Post p, string cache, View v)
    {
        v.Row(r =>
        {
            r.Dock(40, left =>
            {
                left.Avatar(Picture(cache, p.Avatar), Initials(p.Name), 40);
                left.Space();
            });
            r.Fill(body =>
            {
                body.Row(head =>
                {
                    head.Label(p.Name);
                    head.Muted(p.When);
                    head.Space();
                });
                body.Label(p.Text);
                if (p.Photo != 0) body.Image(Picture(cache, p.Photo), 420, 236);
                body.Row(foot =>
                {
                    if (p.Liked) foot.Button($"♥ {p.Likes}", Msg.Like, p.Id, Kind.Primary);
                    else foot.Button($"♡ {p.Likes}", Msg.Like, p.Id, Kind.Ghost);
                    foot.Space();
                });
            });
        });
        v.Divider();
    }

    static void Draw(State s, View v)
    {
        if (s.Token == "") { DrawDoor(s, v); return; }
        v.Split(Layout.Edge, sp =>
        {
            sp.Dock(230, side =>
            {
                side.Page(me =>
                {
                    me.Title("Plaza");
                    me.Row(r =>
                    {
                        r.Avatar(Picture(s.Cache, s.MyAvatar), Initials(s.MyName), 44);
                        r.Label(s.MyName);
                    });
                    me.Item("Everyone", s.Tab == 0, Msg.Tab, 0);
                    me.Item("Following", s.Tab == 1, Msg.Tab, 1);
                    me.Item("People", s.Tab == 2, Msg.Tab, 2);
                    me.Space();
                    me.Field("A picture file for me", s.AvatarPath, Msg.AvatarPath);
                    me.Button("Use as my picture", Msg.SetAvatar, Kind.Secondary);
                    me.Button("Sign out", Msg.SignOut, Kind.Ghost);
                });
            });
            sp.Page(main =>
            {
                if (s.Note != "") main.Callout(Tone.Warn, "That did not work", s.Note);
                if (s.Tab == 2)
                {
                    main.Title("People");
                    main.Scroll(list =>
                    {
                        foreach (var one in s.People)
                        {
                            list.Row(r =>
                            {
                                r.Avatar(Picture(s.Cache, one.Avatar), Initials(one.Name), 40);
                                r.Label(one.Name);
                                r.Space();
                                if (one.Follows) r.Button("Following", Msg.Follow, one.Id, Kind.Secondary);
                                else r.Button("Follow", Msg.Follow, one.Id, Kind.Primary);
                            });
                            list.Divider();
                        }
                        if (s.People.Count == 0) list.Muted("Nobody else is here yet.");
                    });
                }
                else
                {
                    main.Area("What is happening?", s.Draft, 64, Msg.Draft);
                    main.Row(r =>
                    {
                        r.Fill(f => f.Field("A picture file (optional)", s.PhotoPath, Msg.PhotoPath));
                        r.Button("Post", Msg.Post);
                    });
                    main.Divider();
                    main.Scroll(feed =>
                    {
                        foreach (var p in s.Posts) DrawPost(p, s.Cache, feed);
                        if (s.Posts.Count == 0) feed.Muted(s.Tab == 1 ? "Follow someone, and their posts come here." : "Nothing has been posted yet.");
                    });
                }
            });
        });
    }

    static void On(ref State s, Msg msg, Value value)
    {
        switch (msg)
        {
            case Msg.Name: s.Name = value.Text; break;
            case Msg.Password: s.Password = value.Text; break;
            case Msg.SignIn: Enter(s, "/signin"); break;
            case Msg.SignUp: Enter(s, "/signup"); break;
            case Msg.SignOut:
                s.Token = "";
                s.Note = "";
                s.Posts.Clear();
                s.People.Clear();
                break;
            case Msg.Tick: Refresh(s); break;
            case Msg.Tab:
                s.Tab = value.Number;
                Refresh(s);
                break;
            case Msg.Draft: s.Draft = value.Text; break;
            case Msg.PhotoPath: s.PhotoPath = value.Text; break;
            case Msg.AvatarPath: s.AvatarPath = value.Text; break;
            case Msg.Post: Send(s); break;
            case Msg.SetAvatar: SetAvatar(s); break;
            case Msg.Like: Done(s, Ask(s, "POST", $"/posts/{value.Number}/like", "")); break;
            case Msg.Follow: Done(s, Ask(s, "POST", $"/people/{value.Number}/follow", "")); break;
        }
    }

    // PLAZA_TOKEN signs in without the door, and PLAZA_TAB opens a page: for a picture of the window without a click.
    static State Start()
    {
        var s = new State();
        var server = Environment.GetEnvironmentVariable("PLAZA_SERVER") ?? "";
        s.Server = server == "" ? "http://127.0.0.1:8790" : server;
        // Started as an app, the program runs in "/", where nothing can be written: pictures go under the home folder.
        var home = Environment.GetEnvironmentVariable("HOME") ?? "";
        s.Cache = home == "" ? "plaza-cache" : home + "/Library/Caches/Plaza";
        Directory.CreateDirectory(s.Cache);
        s.Token = Environment.GetEnvironmentVariable("PLAZA_TOKEN") ?? "";
        if (s.Token != "")
        {
            var me = Ask(s, "GET", "/me", "");
            s.Me = (int)Json.Number(me, "id");
            s.MyName = Json.Text(me, "name");
            s.Tab = (Environment.GetEnvironmentVariable("PLAZA_TAB") ?? "") == "people" ? 2 : 0;
            Refresh(s);
        }
        return s;
    }

    static void Main() => App.Run<State, Msg>("Plaza", 900, 720, Start(), Draw, On, Layout.Edge, Msg.Tick, 4000);
}
