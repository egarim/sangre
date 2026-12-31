// The core of Singular Framework's data API, served by one program with its documents inside it:
// /health, /api/app/whoami and list, get, put and delete on /api/app/data/{collection}, with a service key,
// revisions (If-Match, If-None-Match) and Singular's error shapes. No PostgreSQL: the documents are in the store.
//   APP=repairs COLLECTIONS=jobs,clients KEY_DIGEST=<SHA-256 of the key> ./out/singular/singular
//   curl -X PUT -H "Authorization: Service <key>" -H "X-App-Id: repairs" -d '{"title":"Brakes"}' \
//        http://127.0.0.1:8790/api/app/data/jobs/job-1
// The contract is docs/guide/reference/http-api.md in egarim/singular-framework. Not here yet: JSON Schema and
// x-rules, owners, metadata, files, the live feed. People sign in at the program's own realm: SignIn.cs.
// ponytail: one app, one tenant and one key, from the environment; they move into the store with provisioning.
// ponytail: Http.Serve answers one request at a time, which is what makes read-check-write safe here.
using System;
using Sangre;

static class Singular
{
    const string Version = "0.1.0";
    const string Letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public static string Db(string method, string path, string body) => Store.Answer(method, "app://db" + path, body);
    public static string Setting(string name, string fallback) => Environment.GetEnvironmentVariable(name) ?? fallback;
    static string Send(int status, string body) => Http.ReplyWith(status, body, new[] { "X-Xafbase-Version", Version });
    static string Refuse(int status, string error, string detail) => Send(status, $"{{\"error\":{Json.Quote(error)},\"detail\":{Json.Quote(detail)}}}");
    static string Conflict(string detail, string current) => Send(409, $"{{\"error\":\"Conflict\",\"detail\":{Json.Quote(detail)},\"currentRevision\":{current}}}");

    // A name made of letters, digits and the signs in `extra`, at most `max` long.
    static bool Named(string text, int max, string extra)
    {
        if (text.Length == 0 || text.Length > max) return false;
        for (var i = 0; i < text.Length; i++)
            if (!(Letters + extra).Contains(text.Substring(i, 1))) return false;
        return true;
    }
    static bool FieldPath(string path)
    {
        foreach (var part in path.Split("."))
            if (!Named(part, 64, "_") || "0123456789".Contains(part.Substring(0, 1))) return false;
        return true;
    }

    static string Two(long n) => n < 10 ? $"0{n}" : $"{n}";
    // Seconds since 1970 as 2026-12-31T08:03:39Z.
    static string Stamp(long seconds)
    {
        long days = seconds / 86400, rest = seconds % 86400;
        long z = days + 719468, era = z / 146097, doe = z - era * 146097;
        long yoe = (doe - doe / 1460 + doe / 36524 - doe / 146096) / 365;
        long doy = doe - (365 * yoe + yoe / 4 - yoe / 100), mp = (5 * doy + 2) / 153;
        long day = doy - (153 * mp + 2) / 5 + 1, month = mp < 10 ? mp + 3 : mp - 9;
        long year = yoe + era * 400;
        if (month <= 2) year += 1;
        return $"{year}-{Two(month)}-{Two(day)}T{Two(rest / 3600)}:{Two(rest % 3600 / 60)}:{Two(rest % 60)}Z";
    }

    // A kept document as the API shows it.
    static string Wire(string collection, string kept) =>
        $"{{\"key\":{Json.Quote(Json.Text(kept, "key"))},\"collection\":{Json.Quote(collection)},\"payload\":{Json.Raw(kept, "p")},\"revision\":{Json.Raw(kept, "revision")},\"owner\":null,\"createdAtUtc\":{Json.Quote(Json.Text(kept, "createdAtUtc"))},\"updatedAtUtc\":{Json.Quote(Json.Text(kept, "updatedAtUtc"))},\"distanceMetres\":null}}";

    // 12, -3 and 4.5 are numbers; 1.2.3, "-" and "" are not.
    static bool Number(string text)
    {
        var digits = text.StartsWith("-") ? text.Substring(1) : text;
        var dot = digits.IndexOf(".");
        if (dot >= 0) digits = digits.Substring(0, dot) + "0" + digits.Substring(dot + 1);
        if (digits.Length == 0 || digits.Length > 30 || dot == 0) return false;
        for (var i = 0; i < digits.Length; i++)
            if (!"0123456789".Contains(digits.Substring(i, 1))) return false;
        return true;
    }

    // A whole number of at most nine digits, or -1.
    static int Whole(string text) => text.Length <= 9 && !text.Contains(".") && !text.StartsWith("-") && Number(text) ? int.Parse(text) : -1;

    // 'text' for a criteria, or the value as it is when it is a number, true, false or null.
    static string Value(string text)
    {
        // "text" is a JSON string, escapes and all: that is how Singular's own client writes every value.
        if (text.Length >= 2 && text.StartsWith("\"") && text.EndsWith("\"")) return "'" + Json.Text($"[{text}]", "0").Replace("'", "''") + "'";
        if (text == "true" || text == "false" || text == "null") return text;
        if (Number(text)) return text;
        return "'" + text.Replace("'", "''") + "'";
    }

    // field=op.value as a criteria over the kept document, or "" when it is not understood.
    static string Filter(string field, string rule)
    {
        var dot = rule.IndexOf(".");
        if (dot < 0 || !FieldPath(field)) return "";
        var (op, value, at) = (rule.Substring(0, dot), rule.Substring(dot + 1), $"[p.{field}]");
        if (op == "eq") return $"{at} = {Value(value)}";
        if (op == "neq") return $"not {at} = {Value(value)}";
        if (op == "gt") return $"{at} > {Value(value)}";
        if (op == "gte") return $"{at} >= {Value(value)}";
        if (op == "lt") return $"{at} < {Value(value)}";
        if (op == "lte") return $"{at} <= {Value(value)}";
        if (op == "in" && value.StartsWith("[") && Json.Count(value, "") > 0)
        {
            var any = "";
            for (var i = 0; i < Json.Count(value, ""); i++) any += (any == "" ? "" : " or ") + $"{at} = {Value(Json.Raw(value, $"{i}"))}";
            return $"({any})";
        }
        if (op == "in" && value.StartsWith("(") && value.EndsWith(")"))
        {
            var any = "";
            foreach (var one in value.Substring(1, value.Length - 2).Split(","))
                any += (any == "" ? "" : " or ") + $"{at} = {Value(one)}";
            return $"({any})";
        }
        // ponytail: like with % at the ends only; ilike and a % in the middle are not understood yet.
        if (op == "like")
        {
            if (value.Length >= 2 && value.StartsWith("\"") && value.EndsWith("\"")) value = Json.Text($"[{value}]", "0");
            var (starts, ends) = (value.EndsWith("%"), value.StartsWith("%"));
            if (value.Length - value.Replace("%", "").Length != (starts ? 1 : 0) + (ends ? 1 : 0)) return "";
            var text = Value("\"" + value.Replace("%", "") + "\"");
            if (value.Replace("%", "").Contains("%")) return "";
            return starts && ends ? $"{at} contains {text}" : starts ? $"{at} startswith {text}" : ends ? $"{at} endswith {text}" : $"{at} = {text}";
        }
        return "";
    }

    static string List(string collection, string query)
    {
        var (where, order, limit, offset, count) = ("", "updatedAtUtc", 50, 0, true);
        foreach (var pair in query.Split("&"))
        {
            var cut = pair.IndexOf("=");
            if (cut < 0) continue;
            var (name, value) = (pair.Substring(0, cut), pair.Substring(cut + 1));
            if (name == "limit") { limit = Whole(value); if (limit < 1) return Refuse(400, "Invalid request", "limit must be a positive whole number."); }
            else if (name == "offset") { offset = Whole(value); if (offset < 0) return Refuse(400, "Invalid request", "offset must be zero or more."); }
            else if (name == "count") count = value != "false";
            else if (name == "order")
            {
                var down = value.EndsWith(".desc");
                var field = down ? value.Substring(0, value.Length - 5) : value.EndsWith(".asc") ? value.Substring(0, value.Length - 4) : value;
                if (!FieldPath(field)) return Refuse(400, "Invalid request", $"'{value}' is not a field to order by.");
                order = $"p.{field}{(down ? " desc" : "")}";
            }
            else
            {
                var one = Filter(name, value);
                if (one == "") return Refuse(400, "Invalid request", $"The filter '{pair}' is not understood.");
                where += (where == "" ? "" : " and ") + one;
            }
        }
        if (limit > 500) limit = 500;
        var tail = where == "" ? "" : $"&where={where}";
        var found = Db("GET", $"/{collection}?limit={limit}&skip={offset}&order={order}{tail}", "");
        var items = "";
        for (var i = 0; i < Json.Count(found, ""); i++) items += (i == 0 ? "" : ",") + Wire(collection, Json.Raw(found, $"{i}"));
        // ponytail: the total reads every match; a counter in the store when collections grow.
        var total = count ? $"{Json.Count(Db("GET", $"/{collection}?limit=1000000{tail}", ""), "")}" : "null";
        return Send(200, $"{{\"items\":[{items}],\"total\":{total},\"limit\":{limit},\"offset\":{offset}}}");
    }

    static string One(string method, string collection, string key, string headers, string body)
    {
        if (!Named(key, 200, "_.:@+-")) return Refuse(400, "Invalid request", "A document key is 1-200 characters of letters, digits and _ . : @ + -.");
        var found = Db("GET", $"/{collection}?where=key = '{key}'", "");
        var kept = Json.Count(found, "") > 0 ? Json.Raw(found, "0") : "";
        if (method == "GET") return kept == "" ? Send(404, "") : Send(200, Wire(collection, kept));
        if (method != "PUT" && method != "DELETE") return Send(405, "");

        var current = kept == "" ? 0 : (int)Json.Number(kept, "revision");
        var (match, none) = (Json.Text(headers, "If-Match").Replace("\"", ""), Json.Text(headers, "If-None-Match"));
        if (match != "" && none != "") return Refuse(400, "Invalid request", "Send If-Match or If-None-Match, not both.");
        if (none != "" && none != "*") return Refuse(400, "Invalid request", "If-None-Match supports only '*'.");
        if (none == "*" && kept != "") return Conflict($"'{key}' already exists in '{collection}' (revision {current}).", $"{current}");
        if (match != "")
        {
            var expected = Whole(match);
            if (expected < 1) return Refuse(400, "Invalid request", "If-Match is a revision: a positive whole number.");
            if (kept == "") return Conflict($"'{key}' in '{collection}' no longer exists; the change was based on revision {expected}.", "null");
            if (expected != current) return Conflict($"'{key}' in '{collection}' is at revision {current}; the change was based on revision {expected}.", $"{current}");
        }
        if (method == "DELETE")
        {
            if (kept == "") return Send(404, "");
            Db("DELETE", $"/{collection}/{Json.Raw(kept, "id")}", "");
            return Send(204, "");
        }
        var payload = body.Trim();
        if (!payload.StartsWith("{") || !payload.EndsWith("}")) return Refuse(400, "Invalid request", "The body must be a JSON object.");
        var now = Stamp(Clock.Seconds());
        var created = kept == "" ? now : Json.Text(kept, "createdAtUtc");
        var next = $"{{\"key\":{Json.Quote(key)},\"p\":{payload},\"revision\":{current + 1},\"createdAtUtc\":{Json.Quote(created)},\"updatedAtUtc\":{Json.Quote(now)}}}";
        var saved = kept == "" ? Db("POST", $"/{collection}", next) : Db("PUT", $"/{collection}/{Json.Raw(kept, "id")}", next);
        return saved == "" ? Refuse(400, "Invalid request", "The body is not JSON the store can keep.") : Send(200, Wire(collection, saved));
    }

    static string Answer(string method, string url, string token, string headers, string body)
    {
        var cut = url.IndexOf("?");
        var (path, query) = (cut < 0 ? url : url.Substring(0, cut), cut < 0 ? "" : url.Substring(cut + 1));
        if (path == "/health") return method == "GET" ? Send(200, $"{{\"status\":\"ok\",\"version\":\"{Version}\",\"apiVersion\":\"1\"}}") : Send(405, "");
        if (path.StartsWith("/realms/")) return SignIn.Route(method, path, headers, body);
        if (!path.StartsWith("/api/app/")) return Refuse(404, "Not found", "No such route.");

        var carried = Json.Text(headers, "Authorization");
        var digest = Setting("KEY_DIGEST", "");
        // A person carries the token they got by signing in (SignIn.cs); a program carries the service key.
        var person = carried.StartsWith("Bearer ") ? SignIn.Who(carried.Substring(7), headers) : "";
        var service = digest != "" && carried.StartsWith("Service ") && Secret.Digest(carried.Substring(8)) == digest;
        if (person == "" && !service) return Refuse(401, "Not authenticated", "No verified token.");
        var app = Json.Text(headers, "X-App-Id");
        if (app == "") return Refuse(400, "No application specified", "X-App-Id is required.");
        if (app != Setting("APP", "app")) return Refuse(404, "Unknown application", $"There is no application '{app}' here.");

        var tenant = Setting("TENANT", "main");
        if (path == "/api/app/whoami")
        {
            var who = person == "" ? "\"subject\":\"service\",\"email\":null,\"displayName\":\"Service account\"" : $"\"subject\":{Json.Quote(Json.Text(person, "sub"))},\"email\":{Json.Quote(Json.Text(person, "email"))},\"displayName\":{Json.Quote(Json.Text(person, "name"))}";
            return Send(200, $"{{\"tenant\":{Json.Quote(tenant)},\"app\":{Json.Quote(app)},{who},\"isTenantAdministrator\":false,\"roles\":[],\"database\":{{\"name\":\"store\",\"scope\":\"tenant\"}},\"tenantKind\":\"standard\",\"isClone\":false,\"cloneExpiresAtUtc\":null,\"trialEndsAt\":null}}");
        }

        var parts = path.Substring(9).Split("/");
        if (parts[0] != "data" || parts.Length < 2 || parts.Length > 3) return Refuse(404, "Not found", "No such route.");
        var collection = parts[1];
        if (!Named(collection, 63, "_") || "0123456789".Contains(collection.Substring(0, 1)) || !$",{Setting("COLLECTIONS", "")},".Contains($",{collection},"))
            return Refuse(404, "Unknown collection", $"The application '{app}' has no collection '{collection}'.");
        if (parts.Length == 3) return One(method, collection, parts[2], headers, body);
        return method == "GET" ? List(collection, query) : Send(405, "");
    }

    static void Main()
    {
        var port = int.Parse(Setting("PORT", "8790"));
        Console.WriteLine($"Singular core {Version}: app '{Setting("APP", "app")}', collections '{Setting("COLLECTIONS", "")}', on port {port}");
        if (Setting("REALM_FILE", "") != "") SignIn.Import(Setting("REALM_FILE", ""));
        Http.Serve(port, Answer, new[] { "Authorization", "X-App-Id", "If-Match", "If-None-Match", "Host" });
    }
}
