// Plaza, a small social network: the server. People sign up, post text and pictures, follow each other and like posts.
// Everything is kept in the ready store; a person carries a token after signing in.
//   ./sangre.sh build sample/plaza-server && PLAZA_PORT=8790 ./out/plaza-server/plaza-server
// Answers are JSON. What goes wrong is {"error":"..."}.
using System;
using Sangre;

static class PlazaServer
{
    static string Db(string method, string path, string body) => Store.Answer(method, "app://db" + path, body);
    static string Error(string why) => $"{{\"error\":{Json.Quote(why)}}}";

    // Letters, digits and _ only: a name goes into criteria and addresses.
    static bool NameOk(string name)
    {
        if (name.Length < 3 || name.Length > 20) return false;
        for (var i = 0; i < name.Length; i++)
            if (!"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_".Contains(name.Substring(i, 1))) return false;
        return true;
    }

    static bool Digits(string text)
    {
        if (text.Length == 0 || text.Length > 9) return false;
        for (var i = 0; i < text.Length; i++)
            if (!"0123456789".Contains(text.Substring(i, 1))) return false;
        return true;
    }

    // A new token for a person. Only its digest is kept, so a copy of the store signs nobody in.
    static string Session(int user, string name)
    {
        var token = Secret.Token();
        Db("POST", "/sessions", $"{{\"digest\":\"{Secret.Digest(token)}\",\"user\":{user}}}");
        return $"{{\"token\":\"{token}\",\"id\":{user},\"name\":{Json.Quote(name)}}}";
    }

    // Who carries this token: their number, or 0.
    static int Who(string token)
    {
        if (token.Length != 64) return 0;
        var found = Db("GET", $"/sessions?digest={Secret.Digest(token)}&limit=1", "");
        return (int)Json.Number(found, "0.user");
    }

    static string SignUp(string body)
    {
        var name = Json.Text(body, "name");
        var password = Json.Text(body, "password");
        if (!NameOk(name)) return Error("A name is 3 to 20 letters, digits or _.");
        if (password.Length < 8) return Error("A password is at least 8 letters.");
        if (Json.Count(Db("GET", $"/users?name={name}&limit=1", ""), "") > 0) return Error("That name is taken.");
        var made = Db("POST", "/users", $"{{\"name\":\"{name}\",\"password\":\"{Secret.Hash(password)}\",\"avatar\":0}}");
        return Session((int)Json.Number(made, "id"), name);
    }

    static string SignIn(string body)
    {
        var name = Json.Text(body, "name");
        var found = NameOk(name) ? Db("GET", $"/users?name={name}&limit=1", "") : "";
        // The same answer for a name that is not there and for a wrong password.
        if (!Secret.Check(Json.Text(body, "password"), Json.Text(found, "0.password"))) return Error("The name or the password is wrong.");
        return Session((int)Json.Number(found, "0.id"), name);
    }

    static string Person(int id, int me)
    {
        var user = Db("GET", $"/users/{id}", "");
        var follows = Json.Count(Db("GET", $"/follows?from={me}&where=to = {id}", ""), "") > 0;
        return $"{{\"id\":{id},\"name\":{Json.Raw(user, "name")},\"avatar\":{(int)Json.Number(user, "avatar")},\"follows\":{(follows ? "true" : "false")},\"me\":{(id == me ? "true" : "false")}}}";
    }

    static string Feed(int me, bool onlyFollowed)
    {
        var where = "";
        if (onlyFollowed)
        {
            where = $"&where=author = {me}";
            var follows = Db("GET", $"/follows?from={me}", "");
            for (var i = 0; i < Json.Count(follows, ""); i++) where += $" or author = {(int)Json.Number(follows, $"{i}.to")}";
        }
        var posts = Db("GET", "/posts?order=id desc&limit=40" + where, "");
        var feed = "";
        for (var i = 0; i < Json.Count(posts, ""); i++)
        {
            var id = (int)Json.Number(posts, $"{i}.id");
            var author = (int)Json.Number(posts, $"{i}.author");
            var likes = Db("GET", $"/likes?post={id}", "");
            var liked = false;
            for (var k = 0; k < Json.Count(likes, ""); k++) if ((int)Json.Number(likes, $"{k}.user") == me) liked = true;
            var user = Db("GET", $"/users/{author}", "");
            feed += (i == 0 ? "" : ",") + $"{{\"id\":{id},\"author\":{author},\"name\":{Json.Raw(user, "name")},\"avatar\":{(int)Json.Number(user, "avatar")},\"text\":{Json.Raw(posts, $"{i}.text")},\"photo\":{(int)Json.Number(posts, $"{i}.photo")},\"at\":{(int)Json.Number(posts, $"{i}.at")},\"likes\":{Json.Count(likes, "")},\"liked\":{(liked ? "true" : "false")}}}";
        }
        return $"{{\"now\":{Clock.Seconds()},\"posts\":[{feed}]}}";
    }

    // A picture arrives as base64 text. It becomes a document of its own, and what uses it keeps its number.
    static int Photo(string data)
    {
        if (data.Length == 0) return 0;
        return (int)Json.Number(Db("POST", "/photos", $"{{\"data\":{Json.Quote(data)}}}"), "id");
    }

    static string Post(int me, string body)
    {
        var text = Json.Text(body, "text").Trim();
        if (text.Length == 0 || text.Length > 500) return Error("A post is 1 to 500 letters.");
        var made = Db("POST", "/posts", $"{{\"author\":{me},\"text\":{Json.Quote(text)},\"photo\":{Photo(Json.Text(body, "photo"))},\"at\":{Clock.Seconds()}}}");
        return made == "" ? Error("The post could not be kept.") : $"{{\"id\":{(int)Json.Number(made, "id")}}}";
    }

    // Like and follow are switches: the same request turns them on, and off again.
    static string Like(int me, int post)
    {
        if (Db("GET", $"/posts/{post}", "") == "") return Error("No such post.");
        var mine = Db("GET", $"/likes?post={post}&where=user = {me}", "");
        if (Json.Count(mine, "") > 0) Db("DELETE", $"/likes/{(int)Json.Number(mine, "0.id")}", "");
        else Db("POST", "/likes", $"{{\"post\":{post},\"user\":{me}}}");
        return $"{{\"liked\":{(Json.Count(mine, "") > 0 ? "false" : "true")}}}";
    }

    static string Follow(int me, int other)
    {
        if (other == me || Db("GET", $"/users/{other}", "") == "") return Error("No such person.");
        var mine = Db("GET", $"/follows?from={me}&where=to = {other}", "");
        if (Json.Count(mine, "") > 0) Db("DELETE", $"/follows/{(int)Json.Number(mine, "0.id")}", "");
        else Db("POST", "/follows", $"{{\"from\":{me},\"to\":{other}}}");
        return $"{{\"follows\":{(Json.Count(mine, "") > 0 ? "false" : "true")}}}";
    }

    static string People(int me)
    {
        var users = Db("GET", "/users?limit=100", "");
        var people = "";
        for (var i = 0; i < Json.Count(users, ""); i++) people += (i == 0 ? "" : ",") + Person((int)Json.Number(users, $"{i}.id"), me);
        return $"[{people}]";
    }

    static string Avatar(int me, string body)
    {
        var photo = Photo(Json.Text(body, "photo"));
        if (photo == 0) return Error("No picture came.");
        var user = Db("GET", $"/users/{me}", "");
        Db("PUT", $"/users/{me}", $"{{\"name\":{Json.Raw(user, "name")},\"password\":{Json.Raw(user, "password")},\"avatar\":{photo}}}");
        return Person(me, me);
    }

    static string Answer(string method, string url, string token, string body)
    {
        var cut = url.IndexOf('?');
        var path = cut < 0 ? url : url.Substring(0, cut);
        var query = cut < 0 ? "" : url.Substring(cut + 1);
        var parts = path.Split('/');                      // "", "posts", "7", "like"
        var what = parts.Length > 1 ? parts[1] : "";
        var number = parts.Length > 2 && Digits(parts[2]) ? int.Parse(parts[2]) : 0;
        if (body.Length > 1000000) return Error("That is too large: a picture can be about 700 KB.");
        if (method == "POST" && what == "signup") return SignUp(body);
        if (method == "POST" && what == "signin") return SignIn(body);
        var me = Who(token);
        if (me == 0) return Error("Sign in first.");
        if (method == "GET" && what == "me") return Person(me, me);
        if (method == "GET" && what == "feed") return Feed(me, query == "following=1");
        if (method == "GET" && what == "people") return People(me);
        if (method == "GET" && what == "photos" && number > 0) return Db("GET", $"/photos/{number}", "");
        if (method == "POST" && what == "posts" && parts.Length == 2) return Post(me, body);
        if (method == "POST" && what == "posts" && parts.Length == 4 && parts[3] == "like" && number > 0) return Like(me, number);
        if (method == "POST" && what == "people" && parts.Length == 4 && parts[3] == "follow" && number > 0) return Follow(me, number);
        if (method == "POST" && what == "me" && parts.Length == 3 && parts[2] == "avatar") return Avatar(me, body);
        return "";
    }

    static void Main()
    {
        var port = Environment.GetEnvironmentVariable("PLAZA_PORT") ?? "";
        // What is looked up by a field gets an index, so it stays quick as the store grows.
        Db("POST", "/_index", "{\"collection\":\"users\",\"field\":\"name\"}");
        Db("POST", "/_index", "{\"collection\":\"sessions\",\"field\":\"digest\"}");
        Db("POST", "/_index", "{\"collection\":\"posts\",\"field\":\"id\"}");
        Db("POST", "/_index", "{\"collection\":\"likes\",\"field\":\"post\"}");
        Db("POST", "/_index", "{\"collection\":\"follows\",\"field\":\"from\"}");
        Console.WriteLine($"Plaza is serving on port {(port == "" ? "8790" : port)}");
        Http.Serve(port == "" ? 8790 : int.Parse(port), Answer);
    }
}
