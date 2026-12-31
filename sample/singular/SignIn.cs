// People who sign in, kept in the program's own store: the part Keycloak plays for Singular Framework.
// Keycloak is the contract. The routes, the answers and their texts are the ones Keycloak 26 gives for a realm
// whose keys are ES256; sample/singular/signin.mjs sends the same requests to both and the outputs must be equal.
//   POST /realms/{realm}/protocol/openid-connect/token     grant_type=password | refresh_token
//   GET  /realms/{realm}/protocol/openid-connect/userinfo  certs  /.well-known/openid-configuration
//   POST /realms/{realm}/protocol/openid-connect/logout
// REALM_FILE names a Keycloak realm file (realm.json): its clients and users are taken in at the start.
// Not here: the browser sign-in pages (authorization code), the admin API, brute-force detection (off by default
// in Keycloak too). ponytail: passwords are PBKDF2-SHA-256 at 600,000 rounds, the figure Keycloak uses for that
// method; Keycloak's default is argon2id, which Blood does not have yet.
using System;
using System.IO;
using Sangre;

static class SignIn
{
    const int AccessLife = 300, RefreshLife = 1800;   // Keycloak's defaults: 5 minutes, and 30 for an idle session
    // A hash of nothing anyone knows: checked when the user does not exist, so that answer takes as long as a wrong password.
    const string Nobody = "pbkdf2$600000$00112233445566778899aabbccddeeff$0000000000000000000000000000000000000000000000000000000000000000";

    public static string Realm() => Singular.Setting("REALM", Singular.Setting("APP", "app"));
    public static string Issuer(string headers) => Singular.Setting("ISSUER", "http://" + Json.Text(headers, "Host")) + "/realms/" + Realm();
    static string Quoted(string text) => "'" + text.Replace("'", "''") + "'";
    static string Plain(int status, string body) => Http.ReplyWith(status, body, new[] { "Cache-Control", "no-store", "Pragma", "no-cache" });
    static string Deny(int status, string error, string description) => Plain(status, $"{{\"error\":\"{error}\",\"error_description\":{Json.Quote(description)}}}");
    static string Challenge(int status, string more) => Http.ReplyWith(status, "", new[] { "WWW-Authenticate", $"Bearer realm=\"{Realm()}\"{more}" });

    static string Uuid()
    {
        var h = Secret.Token();
        return $"{h.Substring(0, 8)}-{h.Substring(8, 4)}-4{h.Substring(13, 3)}-a{h.Substring(17, 3)}-{h.Substring(20, 12)}";
    }

    // One value of a form body (a=1&b=2), or "".
    static string Field(string form, string name)
    {
        foreach (var pair in form.Split("&"))
        {
            var cut = pair.IndexOf("=");
            if (cut > 0 && Http.Unescape(pair.Substring(0, cut)) == name) return Http.Unescape(pair.Substring(cut + 1));
        }
        return "";
    }

    // The realm's signing key: made once and kept in the store.
    static string Key()
    {
        var found = Singular.Db("GET", "/keys?limit=1", "");
        if (Json.Count(found, "") > 0) return Json.Text(found, "0.key");
        var key = Secret.SigningKey();
        Singular.Db("POST", "/keys", $"{{\"key\":\"{key}\"}}");
        return key;
    }
    static string KeyId(string open) => Secret.Digest(open).Substring(0, 32);

    static string Token(string claims)
    {
        var key = Key();
        var text = Secret.Encode($"{{\"alg\":\"ES256\",\"typ\":\"JWT\",\"kid\":\"{KeyId(Secret.PublicKey(key))}\"}}") + "." + Secret.Encode(claims);
        return text + "." + Secret.Sign(key, text);
    }

    // The claims of a token this realm signed that has not run out and is of this kind ("Bearer", "Refresh"), or "".
    static string Claims(string token, string kind, string issuer)
    {
        var parts = token.Split(".");
        if (parts.Length != 3 || !Secret.Signed(Secret.PublicKey(Key()), parts[0] + "." + parts[1], parts[2])) return "";
        var claims = Secret.Decode(parts[1]);
        if (Json.Text(claims, "typ") != kind || Json.Text(claims, "iss") != issuer || Json.Number(claims, "exp") <= Clock.Seconds()) return "";
        return claims;
    }

    static bool Active(string claims)
    {
        var found = Singular.Db("GET", $"/sessions?where=sid = {Quoted(Json.Text(claims, "sid"))}", "");
        return Json.Count(found, "") > 0 && Json.Raw(found, "0.active") == "true";
    }

    // Who carries this access token: its claims, or "" when it is not a good one or its session was signed out.
    public static string Who(string token, string headers)
    {
        var claims = Claims(token, "Bearer", Issuer(headers));
        return claims != "" && Active(claims) ? claims : "";
    }

    // What every token says about the person.
    static string Person(string user)
    {
        var name = (Json.Text(user, "firstName") + " " + Json.Text(user, "lastName")).Trim();
        return $"\"email_verified\":{Json.Raw(user, "emailVerified")},\"name\":{Json.Quote(name)},\"preferred_username\":{Json.Quote(Json.Text(user, "username"))},\"given_name\":{Json.Quote(Json.Text(user, "firstName"))},\"family_name\":{Json.Quote(Json.Text(user, "lastName"))},\"email\":{Json.Quote(Json.Text(user, "email"))}";
    }

    static string Tokens(string user, string client, string sid, string scope, string issuer)
    {
        var (now, sub) = (Clock.Seconds(), Json.Text(user, "sub"));
        var common = $"\"iss\":{Json.Quote(issuer)},\"sub\":\"{sub}\",\"azp\":{Json.Quote(client)},\"sid\":\"{sid}\"";
        var roles = Json.Count(user, "roles") > 0 ? $"\"realm_access\":{{\"roles\":{Json.Raw(user, "roles")}}}," : "";
        var access = Token($"{{\"exp\":{now + AccessLife},\"iat\":{now},\"jti\":\"{Uuid()}\",{common},\"typ\":\"Bearer\",\"acr\":\"1\",{roles}\"scope\":\"{scope}\",{Person(user)}}}");
        var refresh = Token($"{{\"exp\":{now + RefreshLife},\"iat\":{now},\"jti\":\"{Uuid()}\",{common},\"typ\":\"Refresh\",\"scope\":\"{scope}\"}}");
        var id = !scope.StartsWith("openid") ? "" : ",\"id_token\":\"" + Token($"{{\"exp\":{now + AccessLife},\"iat\":{now},\"jti\":\"{Uuid()}\",{common},\"aud\":{Json.Quote(client)},\"typ\":\"ID\",\"acr\":\"1\",{Person(user)}}}") + "\"";
        return Plain(200, $"{{\"access_token\":\"{access}\",\"expires_in\":{AccessLife},\"refresh_expires_in\":{RefreshLife},\"refresh_token\":\"{refresh}\",\"token_type\":\"Bearer\"{id},\"not-before-policy\":0,\"session_state\":\"{sid}\",\"scope\":\"{scope}\"}}");
    }

    static string User(string where)
    {
        var found = Singular.Db("GET", $"/users?where={where}", "");
        return Json.Count(found, "") > 0 ? Json.Raw(found, "0") : "";
    }

    static string Grant(string form, string issuer)
    {
        var grant = Field(form, "grant_type");
        if (grant == "") return Deny(400, "invalid_request", "Missing form parameter: grant_type");
        if (grant != "password" && grant != "refresh_token") return Deny(400, "unsupported_grant_type", "Unsupported grant_type");
        var client = Field(form, "client_id");
        var known = client == "" ? "" : Singular.Db("GET", $"/clients?where=clientId = {Quoted(client)}", "");
        if (Json.Count(known, "") == 0) return Deny(401, "invalid_client", "Invalid client or Invalid client credentials");

        if (grant == "refresh_token")
        {
            var carried = Field(form, "refresh_token");
            if (carried == "") return Deny(400, "invalid_request", "No refresh token");
            var claims = Claims(carried, "Refresh", issuer);
            if (claims == "") return Deny(400, "invalid_grant", "Invalid refresh token");
            if (Json.Text(claims, "azp") != client) return Deny(400, "invalid_grant", "Invalid refresh token. Token client and authorized client don't match");
            if (!Active(claims)) return Deny(400, "invalid_grant", "Session not active");
            var owner = User($"sub = {Quoted(Json.Text(claims, "sub"))}");
            // ponytail: this text was not compared with Keycloak; it needs a user disabled between two requests.
            if (owner == "" || Json.Raw(owner, "enabled") != "true") return Deny(400, "invalid_grant", "User disabled");
            return Tokens(owner, client, Json.Text(claims, "sid"), Json.Text(claims, "scope"), issuer);
        }

        if (Json.Raw(known, "0.direct") != "true") return Deny(400, "unauthorized_client", "Client not allowed for direct access grants");
        var name = Field(form, "username").ToLower();
        if (name == "") return Deny(401, "invalid_request", "Missing parameter: username");
        var user = User($"username = {Quoted(name)} or email = {Quoted(name)}");
        if (user != "" && Json.Raw(user, "enabled") != "true") return Deny(400, "invalid_grant", "Account disabled");
        var right = Secret.Check(Field(form, "password"), user == "" ? Nobody : Json.Text(user, "password"));
        if (user == "" || !right) return Deny(401, "invalid_grant", "Invalid user credentials");
        var sid = Uuid();
        Singular.Db("POST", "/sessions", $"{{\"sid\":\"{sid}\",\"sub\":\"{Json.Text(user, "sub")}\",\"active\":true,\"started\":{Clock.Seconds()}}}");
        return Tokens(user, client, sid, Field(form, "scope").Contains("openid") ? "openid profile email" : "profile email", issuer);
    }

    static string Logout(string form, string issuer)
    {
        var claims = Claims(Field(form, "refresh_token"), "Refresh", issuer);
        if (claims == "") return Http.Reply(400, "{\"error\":\"invalid_grant\",\"error_description\":\"Invalid refresh token\"}");
        var found = Singular.Db("GET", $"/sessions?where=sid = {Quoted(Json.Text(claims, "sid"))}", "");
        if (Json.Count(found, "") > 0)
            Singular.Db("PUT", $"/sessions/{Json.Raw(found, "0.id")}", $"{{\"sid\":\"{Json.Text(found, "0.sid")}\",\"sub\":\"{Json.Text(found, "0.sub")}\",\"active\":false,\"started\":{Json.Raw(found, "0.started")}}}");
        return Http.ReplyWith(204, "", new[] { "Cache-Control", "no-cache" });
    }

    static string UserInfo(string headers)
    {
        var carried = Json.Text(headers, "Authorization");
        if (!carried.StartsWith("Bearer ")) return Challenge(401, "");
        var claims = Claims(carried.Substring(7), "Bearer", Issuer(headers));
        if (claims == "") return Challenge(401, ", error=\"invalid_token\", error_description=\"Token verification failed\"");
        if (!Active(claims)) return Challenge(401, ", error=\"invalid_token\", error_description=\"User session not found or doesn't have client attached on it\"");
        if (!Json.Text(claims, "scope").StartsWith("openid")) return Challenge(403, ", error=\"insufficient_scope\", error_description=\"Missing openid scope\"");
        var user = User($"sub = {Quoted(Json.Text(claims, "sub"))}");
        return user == "" ? Challenge(401, ", error=\"invalid_token\", error_description=\"Token verification failed\"") : Http.Reply(200, $"{{\"sub\":\"{Json.Text(user, "sub")}\",{Person(user)}}}");
    }

    // Everything under /realms/.
    public static string Route(string method, string path, string headers, string body)
    {
        var parts = path.Split("/");   // "", realms, {realm}, ...
        if (parts.Length < 3 || parts[2] != Realm()) return Http.Reply(404, "{\"error\":\"Realm does not exist\"}");
        var (issuer, rest) = (Issuer(headers), path.Substring($"/realms/{Realm()}".Length));
        var oidc = issuer + "/protocol/openid-connect";
        if (rest == "/.well-known/openid-configuration")
            return Http.Reply(200, $"{{\"issuer\":\"{issuer}\",\"token_endpoint\":\"{oidc}/token\",\"userinfo_endpoint\":\"{oidc}/userinfo\",\"end_session_endpoint\":\"{oidc}/logout\",\"jwks_uri\":\"{oidc}/certs\",\"grant_types_supported\":[\"refresh_token\",\"password\"],\"response_types_supported\":[\"none\"],\"subject_types_supported\":[\"public\"],\"id_token_signing_alg_values_supported\":[\"ES256\"],\"scopes_supported\":[\"openid\",\"profile\",\"email\"],\"claims_supported\":[\"sub\",\"iss\",\"name\",\"given_name\",\"family_name\",\"preferred_username\",\"email\",\"acr\"]}}");
        if (rest == "/protocol/openid-connect/certs")
        {
            var open = Secret.PublicKey(Key());
            return Http.Reply(200, $"{{\"keys\":[{{\"kid\":\"{KeyId(open)}\",\"kty\":\"EC\",\"alg\":\"ES256\",\"use\":\"sig\",\"crv\":\"P-256\",\"x\":\"{open.Split(".")[0]}\",\"y\":\"{open.Split(".")[1]}\"}}]}}");
        }
        if (rest == "/protocol/openid-connect/userinfo") return method == "GET" || method == "POST" ? UserInfo(headers) : Http.Reply(405, "{\"error\":\"HTTP 405 Method Not Allowed\"}");
        if (rest != "/protocol/openid-connect/token" && rest != "/protocol/openid-connect/logout") return Http.Reply(404, "{\"error\":\"HTTP 404 Not Found\"}");
        if (method != "POST") return Http.Reply(405, "{\"error\":\"HTTP 405 Method Not Allowed\"}");
        return rest.EndsWith("/token") ? Grant(body, issuer) : Logout(body, issuer);
    }

    // Takes in the clients and users of a Keycloak realm file. Whoever is already in the store stays as they are.
    public static void Import(string file)
    {
        var realm = File.ReadAllText(file);
        for (var i = 0; i < Json.Count(realm, "clients"); i++)
        {
            var id = Json.Text(realm, $"clients.{i}.clientId");
            if (Json.Count(Singular.Db("GET", $"/clients?where=clientId = {Quoted(id)}", ""), "") == 0)
                Singular.Db("POST", "/clients", $"{{\"clientId\":{Json.Quote(id)},\"direct\":{(Json.Raw(realm, $"clients.{i}.directAccessGrantsEnabled") == "true" ? "true" : "false")}}}");
        }
        for (var i = 0; i < Json.Count(realm, "users"); i++)
        {
            var at = $"users.{i}";
            var name = Json.Text(realm, $"{at}.username").ToLower();
            if (User($"username = {Quoted(name)}") != "") continue;
            var roles = Json.Has(realm, $"{at}.realmRoles") ? Json.Raw(realm, $"{at}.realmRoles") : "[]";
            Singular.Db("POST", "/users", $"{{\"sub\":\"{Uuid()}\",\"username\":{Json.Quote(name)},\"email\":{Json.Quote(Json.Text(realm, $"{at}.email").ToLower())},\"firstName\":{Json.Quote(Json.Text(realm, $"{at}.firstName"))},\"lastName\":{Json.Quote(Json.Text(realm, $"{at}.lastName"))},\"enabled\":{Json.Raw(realm, $"{at}.enabled")},\"emailVerified\":{Json.Raw(realm, $"{at}.emailVerified")},\"password\":\"{Secret.Hash(Json.Text(realm, $"{at}.credentials.0.value"))}\",\"roles\":{roles}}}");
        }
    }
}
