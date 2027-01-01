// The C# face of Blood's native UI library. Sangre reads these declarations to type-check
// your program and replaces every call with the Blood equivalent, so the bodies are empty:
// a UI program runs only as a Sangre native build, not on .NET.
using System;
using System.Linq;

namespace Sangre
{
    // Tests: `[Test] public static void Adds() { Assert.Equal(4, Calc.Add(2, 2)); }`, run with `sangre test`.
    [AttributeUsage(AttributeTargets.Method)] public sealed class TestAttribute : Attribute { }
    public static class Assert
    {
        public static void Equal<T>(T expected, T actual) { if (!Equals(expected, actual)) throw new Exception($"expected {expected}, got {actual}"); }
        public static void True(bool condition) { if (!condition) throw new Exception("expected true, got false"); }
        public static void False(bool condition) { if (condition) throw new Exception("expected false, got true"); }
    }

    public enum Kind { Primary, Secondary, Ghost, Danger }
    public enum Tone { Neutral, Accent, Ok, Warn, Danger }

    // What a message brings with it: the number of the row or tab that was picked, or the text that was typed.
    // Change is set by an Editor: 0 = line Number now reads Text, 1 = add an empty line after Number,
    // 2 = remove line Number, 3 = nothing changed (the caret moved).
    public struct Value { public int Number; public string Text; public int Change; }

    public enum Layout { Edge, Padded }   // Edge: content reaches the window's edges. Padded: the usual margin.

    public sealed class View
    {
        // The pieces of a tool window in the style of Visual Studio.
        public void Item<TMsg>(string label, bool selected, TMsg msg, int number, int indent) where TMsg : Enum { }   // a tree row, pushed in by `indent` levels
        public void Tab<TMsg>(string label, bool selected, TMsg msg, int number) where TMsg : Enum { }   // one document tab; put several in a Row
        public void Cells(string[] texts, int[] widths) { }               // one row of a table; the last cell takes the rest
        public void Cells(string[] texts, int[] widths, bool header) { }  // the table's header row
        public void Cells<TMsg>(string[] texts, int[] widths, TMsg msg, int number) where TMsg : Enum { }   // a row you can click
        public void Header(string text) { }                    // the caption strip of a docked panel
        public void Property(string name, string value) { }    // one row of a property grid
        public void Property<TMsg>(string name, string value, TMsg typed, TMsg entered) where TMsg : Enum { }   // a row whose value can be typed over; Enter sends `entered`
        public void Status(string text) { }                    // the blue strip at the bottom of the window
        public void Dock(int width, Action<View> body) { }     // a docked side column, square and flush
        public void Page(Action<View> body) { }                // a Pane with room around its content: the page of an edge-to-edge window
        public void Pane(Action<View> body) { }                // a flush column that takes the space that is left
        public void Bar(Action<View> body) { }                 // a toolbar strip
        public void Tool<TMsg>(string label, TMsg msg) where TMsg : Enum { }                 // a flat toolbar button
        public void Tool<TMsg>(string label, TMsg msg, int number) where TMsg : Enum { }
        public void Tool<TMsg>(string label, TMsg msg, Tone tone) where TMsg : Enum { }      // in a colour, as the green of Start
        public void Category(string text) { }                  // a group title inside a property grid
        public void Item<TMsg>(Tone tone, string icon, string label, bool selected, TMsg msg, int number, int indent) where TMsg : Enum { }   // a tree row with a coloured icon
        public void Layers(Action<View> body) { }              // children lie over each other: the page first, then its Popups
        public void Menu<TMsg>(string[] titles, int open, TMsg msg) where TMsg : Enum { }   // the row of menu titles; a click sends the title's place, or -1 to close
        public void Popup<TMsg>(bool open, int left, int top, int width, TMsg close, int number, Action<View> body) where TMsg : Enum { }   // a panel floating over the window
        public void MenuItem<TMsg>(string text, string keys, TMsg msg) where TMsg : Enum { }                // one row of a menu
        public void MenuItem<TMsg>(string text, string keys, TMsg msg, int number) where TMsg : Enum { }
        public void Shortcut<TMsg>(string keys, TMsg msg) where TMsg : Enum { }                             // "Cmd+S", "Cmd+Shift+B", "F5"
        public void Shortcut<TMsg>(string keys, TMsg msg, int number) where TMsg : Enum { }
        public void Split(Layout layout, Action<View> body) { }   // Split without gaps between its panels
        public void Label(string text) { }
        public void Title(string text) { }   // a heading
        public void Hero(string text) { }    // one very large line, for the number that matters
        public void Muted(string text) { }   // small, quiet text
        public void Badge(string text, Tone tone) { }
        public void Progress(double value, int width) { }   // value from 0 to 1, width in points
        public void Divider() { }
        public void Button<TMsg>(string label, TMsg msg) where TMsg : Enum { }
        public void Button<TMsg>(string label, TMsg msg, Kind kind) where TMsg : Enum { }
        public void Button<TMsg>(string label, TMsg msg, int number) where TMsg : Enum { }   // the message carries `number`
        public void Button<TMsg>(string label, TMsg msg, int number, Kind kind) where TMsg : Enum { }
        public void Item<TMsg>(string label, bool selected, TMsg msg, int number) where TMsg : Enum { }   // one row of a list
        public void Field<TMsg>(string label, string text, TMsg msg) where TMsg : Enum { }   // typing sends msg with value.Text
        public void Tabs<TMsg>(string[] labels, int selected, TMsg msg) where TMsg : Enum { }   // a click sends msg with value.Number
        public void Editor<TMsg>(System.Collections.Generic.List<string> lines, TMsg msg) where TMsg : Enum { }   // lines you can type in
        public void Editor<TMsg>(System.Collections.Generic.List<string> lines, TMsg msg, int mark, Tone tone) where TMsg : Enum { }   // with one line marked
        public void Editor<TMsg>(System.Collections.Generic.List<string> lines, TMsg msg, int mark, Tone tone, int top) where TMsg : Enum { }   // drawn from line `top` on
        // Coloured: only line `caret` is typed in, the rest are drawn from pieces(line): kind, text, kind, text... (k t s c n or "")
        public void Editor<TMsg>(System.Collections.Generic.List<string> lines, TMsg msg, int mark, Tone tone, int top, int caret, Func<string, System.Collections.Generic.List<string>> pieces) where TMsg : Enum { }
        // The same for comments and strings over several lines: opens[i] is what line i starts inside, handed to pieces(line, open)
        public void Editor<TMsg>(System.Collections.Generic.List<string> lines, TMsg msg, int mark, Tone tone, int top, int caret, Func<string, int, System.Collections.Generic.List<string>> pieces, System.Collections.Generic.List<int> opens) where TMsg : Enum { }
        public void Code(string text) { }   // text in a fixed-width font
        public void Scroll(Action<View> body) { }
        public void Scroll(int height, Action<View> body) { }   // the same, with a fixed height   // its content scrolls; takes the space that is left
        public void Panel(int width, Action<View> body) { }   // a side column of fixed width
        public void Split(Action<View> body) { }   // a row as tall as the window: panels and a Fill side by side
        public void Fill(Action<View> body) { }    // a column that takes the space that is left
        public void Card(string title, string subtitle, Action<View> body) { }
        public void Switch<TMsg>(string label, bool on, TMsg msg) where TMsg : Enum { }
        public void Checkbox<TMsg>(string label, bool on, TMsg msg) where TMsg : Enum { }
        // With a number, for controls drawn in a loop: the message says which one it was.
        public void Checkbox<TMsg>(string label, bool on, TMsg msg, int number) where TMsg : Enum { }
        public void Field<TMsg>(string label, string text, TMsg msg, int number) where TMsg : Enum { }
        // A field for a password: it shows a star for each letter. Typing and deleting at the end work as in any
        // field; any other change (in the middle, or pasting over it) starts the text over.
        public void Secret<TMsg>(string label, string text, TMsg msg) where TMsg : Enum { }
        public void Select<TMsg>(string placeholder, string[] options, int selected, bool open, TMsg toggle, TMsg pick, int number) where TMsg : Enum { }   // `toggle` carries it in value.Number, `pick` in value.Change
        public void Radio<TMsg>(string[] labels, int selected, TMsg msg) where TMsg : Enum { }                  // one of several, one under the other; a click sends value.Number
        public void Segments<TMsg>(string[] labels, int selected, int width, TMsg msg) where TMsg : Enum { }    // one of several, side by side in one strip
        public void Select<TMsg>(string placeholder, string[] options, int selected, bool open, TMsg toggle, TMsg pick) where TMsg : Enum { }   // a dropdown: `toggle` opens and closes it, `pick` carries value.Number; -1 is nothing chosen
        public void Slider<TMsg>(string label, int value, int min, int max, TMsg msg) where TMsg : Enum { }     // whole numbers; dragging sends value.Number
        public void Area<TMsg>(string label, string text, int height, TMsg msg) where TMsg : Enum { }           // a Field with a height, for longer text
        public void Dialog<TMsg>(bool open, string title, TMsg close, Action<View> body) where TMsg : Enum { }  // a box over the dimmed window; Escape or a click outside sends `close`
        public void Cells<TMsg>(string[] texts, int[] widths, bool header, TMsg msg, int number) where TMsg : Enum { }   // a header row you can click, to sort
        public void Callout(Tone tone, string title, string message) { }   // a coloured note: Neutral and Accent are "information"
        public void Image(string file, int width, int height) { }          // a PNG, JPEG, GIF or WebP file; empty until it is loaded
        public void Avatar(string file, string initials, int size) { }      // a round picture, or the initials when there is no file
        public void Spinner() { }                                          // a turning ring, for "working"
        public void Row(Action<View> body) { }
        public void Column(Action<View> body) { }
        public void Space() { }
    }

    // Runs a program and waits for it. The answer is everything it printed.
    public static class Shell
    {
        public static string Run(string program, string[] args)
        {
            var info = new System.Diagnostics.ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in args) info.ArgumentList.Add(a);
            using var p = System.Diagnostics.Process.Start(info)!;
            var err = p.StandardError.ReadToEndAsync();
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return text + err.Result;
        }
    }

    // One request to a server; the answer's body as text, or "" when the server could not be reached.
    public static class Http
    {
        static readonly System.Net.Http.HttpClient client = new System.Net.Http.HttpClient();
        static readonly System.Collections.Generic.List<(string Prefix, Func<string, string, string, string> Handler)> locals = new();
        // Requests to an address that starts with `prefix` never leave the program: `handler(method, url, body)` answers
        // them. "" from the handler is status 404. Write it once, in Main, with the prefix as a constant and the handler
        // as a method's name: `Http.Local("app://data", Answer);`
        public static void Local(string prefix, Func<string, string, string, string> handler) => locals.Add((prefix, handler));
        // Answers requests from other programs on this machine: http://127.0.0.1:<port>/... `handler(method, url, body)`
        // gets the address after the host, with %XX read back, and returns the answer; "" is status 404. With a token,
        // a request must carry the header "Authorization", "Bearer <token>" or it gets 401. It does not return.
        // Requests are answered one at a time, and the traffic is not encrypted.
        public static void Serve(int port, Func<string, string, string, string> handler, string token = "") => Listen(port, handler, token, false, null, false);
        // The same for other machines too. It needs a token.
        public static void ServeAll(int port, Func<string, string, string, string> handler, string token) => Listen(port, handler, token, true, null, false);
        // With a method of four parameters, (method, url, token, body), the method gets the token the request carried
        // ("" when none) and decides itself who may do what: that is how each person signs in as themselves.
        public static void Serve(int port, Func<string, string, string, string, string> handler) => Listen(port, (m, u, b) => "", "", false, handler, false);
        public static void ServeAll(int port, Func<string, string, string, string, string> handler) => Listen(port, (m, u, b) => "", "", true, handler, false);
        // Several requests at a time (up to eight natively). The method then runs more than once at the same moment:
        // two requests that read a document and write it back can undo each other. Good for a method that mostly asks others.
        public static void ServeMany(int port, Func<string, string, string, string> handler, string token = "") => Listen(port, handler, token, false, null, true);
        public static void ServeManyAll(int port, Func<string, string, string, string> handler, string token) => Listen(port, handler, token, true, null, true);
        public static void ServeMany(int port, Func<string, string, string, string, string> handler) => Listen(port, (m, u, b) => "", "", false, handler, true);
        public static void ServeManyAll(int port, Func<string, string, string, string, string> handler) => Listen(port, (m, u, b) => "", "", true, handler, true);
        // A method of five parameters, `(method, url, token, headers, body) => answer`, also gets the request's headers
        // it asked for, as JSON: `Http.Serve(8080, Answer, new[] { "X-App-Id", "If-Match" })` gives
        // {"X-App-Id":"shop","If-Match":"3"}; a header the request did not carry is left out.
        public static void Serve(int port, Func<string, string, string, string, string, string> handler, string[] headers) => Listen(port, (m, u, b) => "", "", false, null, false, handler, headers);
        public static void ServeAll(int port, Func<string, string, string, string, string, string> handler, string[] headers) => Listen(port, (m, u, b) => "", "", true, null, false, handler, headers);
        public static void ServeMany(int port, Func<string, string, string, string, string, string> handler, string[] headers) => Listen(port, (m, u, b) => "", "", false, null, true, handler, headers);
        public static void ServeManyAll(int port, Func<string, string, string, string, string, string> handler, string[] headers) => Listen(port, (m, u, b) => "", "", true, null, true, handler, headers);
        // An answer with a status of its own: `return Http.Reply(409, "{\"error\":\"Conflict\"}");`. ReplyWith adds
        // headers, written like those of Http.Ask: `Http.ReplyWith(200, body, new[] { "ETag", "3" })`.
        public static string Reply(int status, string body) => ReplyWith(status, body, new string[0]);
        public static string ReplyWith(int status, string body, string[] headers) => "\u0001" + status + "\n" + string.Concat(headers.Select(h => h + "\n")) + "\n" + body;
        // Several requests at a time, and safe for a method that reads and then writes: GET requests run together,
        // any other request runs alone, after the requests before it have finished. A GET must not change anything
        // that a second GET at the same moment could change differently.
        public static void ServeTogether(int port, Func<string, string, string, string, string, string> handler, string[] headers) { together = true; Listen(port, (m, u, b) => "", "", false, null, true, handler, headers); }
        public static void ServeTogetherAll(int port, Func<string, string, string, string, string, string> handler, string[] headers) { together = true; Listen(port, (m, u, b) => "", "", true, null, true, handler, headers); }
        // What a GET answers under ServeTogether when it finds it has to write, before writing anything: the method
        // is then run again alone, and finds "Sangre-Alone":"true" among its headers.
        public static string Alone() => "\u0002";
        static bool together;
        static readonly System.Threading.ReaderWriterLockSlim gate = new();
        // An answer that is a file's bytes: `Http.ReplyFile(200, "files/a.png", new[] { "Content-Type", "image/png" })`.
        // A file that cannot be read is 404. To be sent a file, ask for the header "Sangre-Body-Base64" in Http.Serve:
        // a PUT or POST then carries its body's bytes there as base64, for Files.FromBase64. Up to 32 MB natively.
        public static string ReplyFile(int status, string path, string[] headers) => ReplyWith(status, "\u0003" + path, headers);
        // The same for bytes the program holds as base64, such as a file it was handed by another server.
        public static string ReplyBytes(int status, string base64, string[] headers) => ReplyWith(status, "\u0004" + base64, headers);
        public static void SangreServe(int port, string token, bool network, bool checks, int many, string[] headers) { }   // what Sangre turns the four above into
        static void Listen(int port, Func<string, string, string, string> handler, string token, bool network, Func<string, string, string, string, string> checking, bool many, Func<string, string, string, string, string, string> full = null, string[] wanted = null)
        {
            if (network && token == "" && checking == null && full == null) { Console.Error.WriteLine("sangre: Http.ServeAll needs a token; nothing is served"); return; }
            // HTTPS is the native program's: HttpListener cannot take a certificate from a file on every system.
            if ((Environment.GetEnvironmentVariable("SANGRE_TLS_CERT") ?? "") != "" || (Environment.GetEnvironmentVariable("SANGRE_TLS_KEY") ?? "") != "")
            { Console.Error.WriteLine("sangre: SANGRE_TLS_CERT and SANGRE_TLS_KEY are for the native program; on .NET nothing is served with them set"); return; }
            var listener = new System.Net.HttpListener();
            listener.Prefixes.Add($"http://{(network ? "+" : "127.0.0.1")}:{port}/");
            try { listener.Start(); } catch (Exception) { Console.Error.WriteLine($"sangre: cannot serve on port {port}"); return; }
            while (true)
            {
                try
                {
                    var context = listener.GetContext();
                    if (many) System.Threading.Tasks.Task.Run(() => { try { Answer(context, handler, token, checking, full, wanted); } catch (Exception) { } });
                    else Answer(context, handler, token, checking, full, wanted);
                }
                catch (Exception) { }   // a client that went away mid-answer must not stop the server
            }
        }
        static void Answer(System.Net.HttpListenerContext context, Func<string, string, string, string> handler, string token, Func<string, string, string, string, string> checking, Func<string, string, string, string, string, string> full, string[] wanted)
        {
            {
                var (request, response) = (context.Request, context.Response);
                var answer = "";
                if (token != "" && request.Headers["Authorization"] != "Bearer " + token) response.StatusCode = 401;
                else if (request.HttpMethod is not ("GET" or "POST" or "PUT" or "DELETE" or "PATCH")) response.StatusCode = 405;
                else
                {
                    var body = "";
                    var carried = request.Headers["Authorization"] ?? "";
                    var bearer = carried.StartsWith("Bearer ") ? carried.Substring(7) : "";
                    var url = Uri.UnescapeDataString(request.RawUrl ?? "");
                    var sent = new System.IO.MemoryStream(); request.InputStream.CopyTo(sent);
                    try { body = new System.Text.UTF8Encoding(false, true).GetString(sent.ToArray()); } catch (Exception) { body = ""; }
                    var headers = "{" + string.Join(",", (wanted ?? new string[0]).Where(name => name == "Sangre-Body-Base64" ? request.HttpMethod is "PUT" or "POST" : request.Headers[name] != null).Select(name => Json.Quote(name) + ":" + Json.Quote(name == "Sangre-Body-Base64" ? Convert.ToBase64String(sent.ToArray()) : request.Headers[name]!))) + "}";
                    if (together) { if (request.HttpMethod == "GET") gate.EnterReadLock(); else gate.EnterWriteLock(); }
                    try { answer = full != null ? full(request.HttpMethod, url, bearer, headers, body) : checking != null ? checking(request.HttpMethod, url, bearer, body) : handler(request.HttpMethod, url, body); } catch (Exception) { }
                    finally { if (together) { if (request.HttpMethod == "GET") gate.ExitReadLock(); else gate.ExitWriteLock(); } }
                    if (together && full != null && request.HttpMethod == "GET" && answer == "\u0002")
                    {
                        gate.EnterWriteLock();
                        try { answer = full("GET", url, bearer, headers.Length > 2 ? "{\"Sangre-Alone\":\"true\"," + headers.Substring(1) : "{\"Sangre-Alone\":\"true\"}", body); } catch (Exception) { answer = ""; }
                        finally { gate.ExitWriteLock(); }
                    }
                    response.StatusCode = answer == "" ? 404 : 200;
                    if (answer.Length > 0 && answer[0] == '\u0001')   // Http.Reply: the status, then name and value lines, an empty line, the body
                    {
                        var lines = answer.Substring(1, answer.IndexOf("\n\n", StringComparison.Ordinal) - 1).Split('\n');
                        answer = answer.Substring(answer.IndexOf("\n\n", StringComparison.Ordinal) + 2);
                        response.StatusCode = int.Parse(lines[0]);
                        for (var i = 1; i + 1 < lines.Length; i += 2) response.Headers[lines[i]] = lines[i + 1];
                    }
                    response.ContentType ??= answer.Length > 0 && (answer[0] == '\u0003' || answer[0] == '\u0004') ? "application/octet-stream" : answer.StartsWith("{") || answer.StartsWith("[") ? "application/json" : "text/plain; charset=utf-8";
                }
                var bytes = System.Text.Encoding.UTF8.GetBytes(answer);
                if (answer.Length > 0 && answer[0] == '\u0003') { try { bytes = System.IO.File.ReadAllBytes(answer.Substring(1)); } catch (Exception) { bytes = new byte[0]; response.StatusCode = 404; } }
                if (answer.Length > 0 && answer[0] == '\u0004') { try { bytes = Convert.FromBase64String(answer.Substring(1)); } catch (Exception) { bytes = new byte[0]; response.StatusCode = 500; } }
                response.ContentLength64 = bytes.Length;
                response.OutputStream.Write(bytes, 0, bytes.Length);
                response.Close();
            }
        }
        // Text made safe to put in an address: "people?where=" + Http.Escape("team = 'red'")
        public static string Escape(string text) => Uri.EscapeDataString(text);
        public static string Unescape(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));   // one value of a form or a query: %XX and + read back
        public static string Get(string url) => Send("GET", url, new string[0], "");
        public static string Post(string url, string json) => Send("POST", url, new string[0], json);
        // headers: name, value, name, value. A body is sent as JSON.
        public static string Send(string method, string url, string[] headers, string body) => Ask(method, url, headers, body).Body;
        // The same with the status: 200, 404, ... and 0 when the server could not be reached.
        public static (int Status, string Body) Ask(string method, string url, string[] headers, string body)
        {
            foreach (var local in locals)
                if (url.StartsWith(local.Prefix)) { var answer = local.Handler(method, url, body); return (answer == "" ? 404 : 200, answer); }
            try
            {
                var request = new System.Net.Http.HttpRequestMessage(new System.Net.Http.HttpMethod(method), url);
                request.Headers.TryAddWithoutValidation("User-Agent", "blood");
                for (var i = 0; i + 1 < headers.Length; i += 2) request.Headers.TryAddWithoutValidation(headers[i], headers[i + 1]);
                if (body != "") request.Content = new System.Net.Http.StringContent(body, System.Text.Encoding.UTF8, "application/json");
                var reply = client.Send(request);
                return ((int)reply.StatusCode, reply.Content.ReadAsStringAsync().Result);
            }
            catch (Exception) { return (0, ""); }
        }
        // A file sent as the body of a request: `Http.Upload("PUT", url, headers, "photo.png")`. Gives the status and
        // the answer as text. A Content-Type among the headers is the file's.
        public static (int Status, string Body) Upload(string method, string url, string[] headers, string path) => File(method, url, headers, path, true);
        // An answer written to a file: `Http.Download(url, headers, "photo.png")`. The file is written when the status
        // is 2xx; otherwise the answer comes back as text, which is how a storage service says what went wrong.
        public static (int Status, string Body) Download(string url, string[] headers, string path) => File("GET", url, headers, path, false);
        static (int, string) File(string method, string url, string[] headers, string path, bool upload)
        {
            try
            {
                var request = new System.Net.Http.HttpRequestMessage(new System.Net.Http.HttpMethod(method), url);
                if (upload) request.Content = new System.Net.Http.ByteArrayContent(System.IO.File.ReadAllBytes(path));
                for (var i = 0; i + 1 < headers.Length; i += 2)
                    if (upload && headers[i].ToLowerInvariant() == "content-type") request.Content.Headers.TryAddWithoutValidation(headers[i], headers[i + 1]);
                    else request.Headers.TryAddWithoutValidation(headers[i], headers[i + 1]);
                var reply = client.Send(request);
                var status = (int)reply.StatusCode;
                if (upload || status < 200 || status > 299) return (status, reply.Content.ReadAsStringAsync().Result);
                System.IO.File.WriteAllBytes(path, reply.Content.ReadAsByteArrayAsync().Result);
                return (status, "");
            }
            catch (Exception) { return (0, ""); }
        }
    }

    /// <summary>Distances on the Earth, as PostGIS measures them for geography.</summary>
    public static class Geo
    {
        const double F = 1 / 298.257223563;
        // What the longitude `lam` on the helper sphere stands for on the ellipsoid, then sin s, cos s, s, cos2 a, cos 2sm.
        static double[] Back(double lam, double su1, double cu1, double su2, double cu2)
        {
            double sl = Math.Sin(lam), cl = Math.Cos(lam), x = cu2 * sl, y = cu1 * su2 - su1 * cu2 * cl;
            double ss = Math.Sqrt(x * x + y * y), cs = su1 * su2 + cu1 * cu2 * cl;
            if (ss == 0.0) return new[] { lam, 0.0, cs, 0.0, 0.0, 0.0 };
            double sig = Math.Atan2(ss, cs), sa = cu1 * cu2 * sl / ss, c2a = 1.0 - sa * sa;
            double c2m = c2a == 0.0 ? 0.0 : cs - 2.0 * su1 * su2 / c2a, c = F / 16.0 * c2a * (4.0 + F * (4.0 - 3.0 * c2a));
            return new[] { lam - (1.0 - c) * F * sa * (sig + c * ss * (c2m + c * cs * (-1.0 + 2.0 * c2m * c2m))), ss, cs, sig, c2a, c2m };
        }
        /// <summary>Metres between two points on the WGS84 ellipsoid: longitude first, in degrees. Within 0.2 mm of PostGIS's ST_Distance.</summary>
        public static double Metres(double lng1, double lat1, double lng2, double lat2)
        {
            const double pi = 3.141592653589793, a = 6378137.0, b = a * (1.0 - F);
            var u1 = Math.Atan2((1.0 - F) * Math.Tan(lat1 * pi / 180.0), 1.0);
            var u2 = Math.Atan2((1.0 - F) * Math.Tan(lat2 * pi / 180.0), 1.0);
            var l = Math.Abs(lng2 - lng1) * pi / 180.0;
            if (l > pi) l = 2.0 * pi - l;
            double su1 = Math.Sin(u1), cu1 = Math.Cos(u1), su2 = Math.Sin(u2), cu2 = Math.Cos(u2);
            double lam = l, step = 1.0;
            var r = Back(lam, su1, cu1, su2, cu2);
            for (var n = 0; n < 40 && step > 0.0000000000001; n++)
            {
                r = Back(lam, su1, cu1, su2, cu2);
                var next = lam + l - r[0];
                step = Math.Abs(next - lam);
                lam = next;
                if (lam > pi) break;
            }
            if (step > 0.0000000000001)
            {
                double lo = l, hi = pi;
                for (var i = 0; i < 60; i++)
                {
                    lam = (lo + hi) / 2.0;
                    r = Back(lam, su1, cu1, su2, cu2);
                    if (r[0] < l) lo = lam; else hi = lam;
                }
                r = Back(lam, su1, cu1, su2, cu2);
            }
            double ss = r[1], cs = r[2], sig = r[3], c2a = r[4], c2m = r[5];
            if (ss == 0.0 && lam < 1.0) return 0.0;
            if (ss < 0.000000001 && lam > 3.0)
            {
                // Opposite points: every direction leads there, and the longitude picks one.
                var sa = 0.0;
                for (var i = 0; i < 20; i++)
                {
                    c2a = 1.0 - sa * sa;
                    sa = (pi - l) / ((1.0 - F / 16.0 * c2a * (4.0 + F * (4.0 - 3.0 * c2a))) * F * pi);
                    if (sa > 1.0) sa = 1.0;
                }
                c2a = 1.0 - sa * sa; ss = 0.0; cs = -1.0; sig = pi;
                c2m = c2a == 0.0 ? 0.0 : -1.0 + 2.0 * su1 * su1 / c2a;
            }
            var uu = c2a * (a * a - b * b) / (b * b);
            var big = 1.0 + uu / 16384.0 * (4096.0 + uu * (-768.0 + uu * (320.0 - 175.0 * uu)));
            var small = uu / 1024.0 * (256.0 + uu * (-128.0 + uu * (74.0 - 47.0 * uu)));
            var ds = small * ss * (c2m + small / 4.0 * (cs * (-1.0 + 2.0 * c2m * c2m) - small / 6.0 * c2m * (-3.0 + 4.0 * ss * ss) * (-3.0 + 4.0 * c2m * c2m)));
            return b * big * (sig - ds);
        }
    }

    // A ready handler for Http.Local: collections of JSON documents kept on this machine.
    //   Http.Local("app://data", Store.Answer);
    //   GET app://data/customers            every document, as a list   ?limit=20  ?after=41  ?field=value  ?where=criteria (last)
    //   GET app://data/customers/7          one document
    //   POST app://data/customers           adds the body, numbers it ("id"), returns it
    //   PUT app://data/customers/7          replaces it        DELETE removes it and returns what it was
    // The folder is $SANGRE_STORE, or "store" under the folder the program runs in. Natively it is Blood's kv store;
    // on .NET this class keeps one file for each document, so the two folders are not the same files.
    // Collections of JSON documents on this machine, as the answers of a small server. Use it as a handler:
    //   Http.Local("app://data", Store.Answer);      inside the program
    //   Http.Serve(8080, Store.Answer, token);       for other programs: http://host:8080/data/customers
    // Then, with the address after the host:
    //   GET /customers          a list   ?limit=20 ?skip=40 ?after=41 ?order=seats or ?order=seats desc ?field=value ?where=criteria (last)
    //   GET /customers/7        one document
    //   POST /customers         adds the body, numbers it ("id"), returns it
    //   PUT /customers/7        replaces it, or adds it under that number     DELETE /customers/7   removes it and returns what it was
    //   POST /_index            {"collection":"customers","field":"team"}: field=value and order=field then read only what they need
    //   POST /_batch            [{"method":"POST","path":"/customers","body":{...}}, ...]: all of them or none
    //   POST /_backup           {"name":"monday"}: a copy of the whole store in the folder <store>.backup-monday, which must be new
    // "" is "not found". The folder is $SANGRE_STORE, or "store" where the program runs; only one program can have it
    // open. A collection's name is letters, digits, - and _. Built by Sangre the documents are in Blood's kv store;
    // under .NET this class keeps one file for each, so the two do not share a folder, and an index changes nothing.
    public static class Store
    {
        static string WithId(long id, string body)
        {
            var rest = body.Trim().Substring(1).Trim();
            return rest == "}" ? $"{{\"id\":{id}}}" : $"{{\"id\":{id},{rest}";
        }
        static bool NameOk(string name) => name.Length is > 0 and <= 64 && name[0] != '_' && System.Linq.Enumerable.All(name, c => c is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '-' or '_');
        // What a field sorts by: nothing and null first, then numbers by size, then texts by their letters.
        static string SortKey(string doc, string field)
        {
            var raw = Json.Raw(doc, field);
            if (raw == "") return "!";
            if (raw[0] == '"') return "s" + Json.Text(doc, field);
            if (!double.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)) return "!" + raw;
            return "n" + ((long)Math.Floor(Math.Clamp(n, -4000000000000.0, 4000000000000.0) * 1000000.0 + 0.5) + 4611686018427387904).ToString("D20");
        }
        static string[] Files(string dir)
        {
            if (!System.IO.Directory.Exists(dir)) return new string[0];
            var files = System.IO.Directory.GetFiles(dir, "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            return files;
        }
        static string List(string dir, string query)
        {
            long limit = 0, skip = 0, after = 0;
            var (order, down, criteria) = ("", false, "");   // ?where=... goes last, and runs to the end of the address
            var filters = new System.Collections.Generic.List<(string, string)>();
            string[] near = null, box = null;   // near=lngField,latField,lng,lat,metres  box=lngField,latField,west,south,east,north
            if (query.StartsWith("where=")) { criteria = query.Substring(6); query = ""; }
            else if (query.IndexOf("&where=") is var w and >= 0) { criteria = query.Substring(w + 7); query = query.Substring(0, w); }
            foreach (var pair in query.Split('&'))
            {
                var eq = pair.IndexOf('=');
                if (eq < 0) continue;
                var (field, value) = (pair.Substring(0, eq), pair.Substring(eq + 1));
                if (field == "limit") limit = long.Parse(value);
                else if (field == "skip") skip = long.Parse(value);
                else if (field == "after") after = long.Parse(value);
                else if (field == "near") near = value.Split(',');
                else if (field == "box") box = value.Split(',');
                else if (field == "order") { down = value.EndsWith(" desc"); order = down ? value.Substring(0, value.Length - 5) : value.EndsWith(" asc") ? value.Substring(0, value.Length - 4) : value; }
                else filters.Add((field, value));
            }
            if (near is { Length: not 5 } || box is { Length: not 6 }) return "[]";
            static double Coord(string doc, string field) => double.TryParse(Json.Raw(doc, field), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : 1000;
            static double Num(string text) => double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
            var rows = new System.Collections.Generic.List<(string Key, long Id, string Doc)>();
            if (near != null || box != null)
            {
                // ponytail: reads every document of the collection; a grid index when a collection of places grows.
                foreach (var file in Files(dir))
                {
                    var doc = System.IO.File.ReadAllText(file);
                    if (!filters.TrueForAll(f => Json.Text(doc, f.Item1) == f.Item2) || !Json.Matches(doc, criteria)) continue;
                    long mm = 0;
                    if (near != null)
                    {
                        var (x, y) = (Coord(doc, near[0]), Coord(doc, near[1]));
                        if (Math.Abs(x) > 180 || Math.Abs(y) > 90) continue;
                        var d = Geo.Metres(Num(near[2]), Num(near[3]), x, y);
                        if (d > Num(near[4])) continue;
                        mm = (long)Math.Floor(d * 1000.0 + 0.5);
                    }
                    if (box != null)
                    {
                        var (x, y, west, east) = (Coord(doc, box[0]), Coord(doc, box[1]), Num(box[2]), Num(box[4]));
                        if (Math.Abs(x) > 180 || y < Num(box[3]) || y > Num(box[5])) continue;
                        if (west <= east ? x < west || x > east : x < west && x > east) continue;
                    }
                    if (near != null) doc = doc.Substring(0, doc.Length - 1) + $",\"distanceMetres\":{mm / 1000}.{mm % 1000:D3}}}";
                    rows.Add((mm.ToString("D14"), long.Parse(System.IO.Path.GetFileNameWithoutExtension(file)), doc));
                }
                order = "distance"; down = false;
            }
            else foreach (var file in Files(dir))
            {
                var id = long.Parse(System.IO.Path.GetFileNameWithoutExtension(file));
                if (order == "" && id <= after) continue;
                var doc = System.IO.File.ReadAllText(file);
                if (!filters.TrueForAll(f => Json.Text(doc, f.Item1) == f.Item2) || !Json.Matches(doc, criteria)) continue;
                rows.Add((order == "" ? "" : SortKey(doc, order), id, doc));
            }
            if (order != "") rows.Sort((x, y) => string.CompareOrdinal(x.Key, y.Key) is var c and not 0 ? c : x.Id.CompareTo(y.Id));
            if (down) rows.Reverse();
            var found = new System.Collections.Generic.List<string>();
            foreach (var row in rows)
            {
                if (skip-- > 0) continue;
                if (limit > 0 && found.Count >= limit) break;
                found.Add(row.Doc);
            }
            return "[" + string.Join(",", found) + "]";
        }
        // One write, not yet done: the document it leaves, or "" when it cannot be done. `writes` gets file and text; null removes.
        static string Plan(string folder, string method, string[] parts, string body, System.Collections.Generic.Dictionary<string, long> counters, System.Collections.Generic.List<(string, string)> writes)
        {
            if (parts.Length == 0 || !NameOk(parts[0])) return "";
            // A document is one JSON object, whole and well formed: a broken one would break every list it is in.
            if (method != "DELETE" && System.Text.Json.JsonDocument.Parse(body).RootElement.ValueKind != System.Text.Json.JsonValueKind.Object) return "";
            var dir = System.IO.Path.Combine(folder, parts[0]);
            string File(long id) => System.IO.Path.Combine(dir, id.ToString("D12") + ".json");
            if (parts.Length == 1 && method == "POST")
            {
                var counter = System.IO.Path.Combine(dir, "next");
                var next = (counters.TryGetValue(dir, out var c) ? c : System.IO.File.Exists(counter) ? long.Parse(System.IO.File.ReadAllText(counter)) : 0) + 1;
                counters[dir] = next;
                writes.Add((counter, next.ToString()));
                writes.Add((File(next), WithId(next, body)));
                return WithId(next, body);
            }
            if (parts.Length < 2 || method != "PUT" && method != "DELETE") return "";
            var id = long.Parse(parts[1]);
            if (method == "DELETE") { if (!System.IO.File.Exists(File(id))) return ""; writes.Add((File(id), null)); return System.IO.File.ReadAllText(File(id)); }
            writes.Add((File(id), WithId(id, body)));
            return WithId(id, body);
        }
        static void Write(System.Collections.Generic.List<(string File, string Text)> writes)
        {
            foreach (var w in writes)
            {
                if (w.Text == null) { System.IO.File.Delete(w.File); continue; }
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(w.File)!);
                System.IO.File.WriteAllText(w.File, w.Text);
            }
        }

        public static string Answer(string method, string url, string body)
        {
            try
            {
                var folder = Environment.GetEnvironmentVariable("SANGRE_STORE") ?? "store";
                var cut = url.IndexOf("://");
                var path = cut < 0 ? url : url.Substring(cut + 3);
                var query = "";
                if (path.IndexOf('?') is var q and >= 0) { query = path.Substring(q + 1); path = path.Substring(0, q); }
                var all = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (all.Length < 2) return "";           // all[0] is the host of the address: app://data/customers/7
                var parts = all[1..];
                var name = parts[0];
                var counters = new System.Collections.Generic.Dictionary<string, long>();
                var writes = new System.Collections.Generic.List<(string, string)>();
                if (name == "_index" && method == "POST")
                {
                    var (collection, field) = (Json.Text(body, "collection"), Json.Text(body, "field"));
                    if (!NameOk(collection) || field.Length is 0 or > 64 || field.Contains('/') || field.Contains('\u0001')) return "";
                    return $"{{\"collection\":{Json.Quote(collection)},\"field\":{Json.Quote(field)},\"documents\":{Files(System.IO.Path.Combine(folder, collection)).Length}}}";
                }
                if (name == "_batch" && method == "POST")
                {
                    var done = new System.Collections.Generic.List<string>();
                    for (var at = 0; at < Json.Count(body, ""); at++)
                    {
                        var op = Json.Raw(body, at.ToString());
                        var one = Plan(folder, Json.Text(op, "method"), Json.Text(op, "path").Split('/', StringSplitOptions.RemoveEmptyEntries), Json.Raw(op, "body"), counters, writes);
                        if (one == "") return "";        // nothing was written: the batch is dropped whole
                        done.Add(one);
                    }
                    Write(writes);
                    return "[" + string.Join(",", done) + "]";
                }
                if (name == "_backup" && method == "POST")
                {
                    var label = Json.Text(body, "name");
                    if (!NameOk(label)) return "";
                    var to = folder + ".backup-" + label;
                    if (System.IO.Directory.Exists(to) && System.IO.Directory.GetFileSystemEntries(to).Length > 0) return "";
                    var documents = 0;
                    foreach (var file in System.IO.Directory.Exists(folder) ? System.IO.Directory.GetFiles(folder, "*", System.IO.SearchOption.AllDirectories) : new string[0])
                    {
                        var copy = System.IO.Path.Combine(to, System.IO.Path.GetRelativePath(folder, file));
                        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(copy)!);
                        System.IO.File.Copy(file, copy);
                        if (file.EndsWith(".json")) documents++;
                    }
                    System.IO.Directory.CreateDirectory(to);
                    return $"{{\"name\":{Json.Quote(label)},\"documents\":{documents}}}";
                }
                if (!NameOk(name)) return "";
                var dir = System.IO.Path.Combine(folder, name);
                if (method == "GET" && parts.Length == 1) return List(dir, query);
                if (method == "GET")
                {
                    var file = System.IO.Path.Combine(dir, long.Parse(parts[1]).ToString("D12") + ".json");
                    return System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file) : "";
                }
                var result = Plan(folder, method, parts, body, counters, writes);
                if (result != "") Write(writes);
                return result;
            }
            catch (Exception) { return ""; }
        }
    }

    // Passwords and tokens.
    public static class Secret
    {
        // What a hidden field (View.Secret) holds after a change: `held` is what it held, `typed` what the field
        // then showed, stars and new letters. The field works this out itself; here it is for a check.
        public static string Typed(string held, string typed)
        {
            var letters = new System.Globalization.StringInfo(held);
            var shown = new string('*', letters.LengthInTextElements);
            if (typed.StartsWith(shown, StringComparison.Ordinal)) return held + typed.Substring(shown.Length);
            if (shown.StartsWith(typed, StringComparison.Ordinal)) return letters.SubstringByTextElements(0, typed.Length);
            return typed.Replace("*", "");
        }
        // What to keep in place of a password: "pbkdf2$600000$<salt>$<hash>". Different every time, also for the same password.
        public static string Hash(string password)
        {
            var salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
            return $"pbkdf2$600000${Convert.ToHexString(salt).ToLowerInvariant()}${Convert.ToHexString(Derive(password, salt, 600000)).ToLowerInvariant()}";
        }
        // Is this the password that was kept? False for anything that Hash did not make.
        public static bool Check(string password, string kept)
        {
            try
            {
                var parts = kept.Split('$');
                if (parts.Length != 4 || parts[0] != "pbkdf2" || !int.TryParse(parts[1], out var rounds) || rounds <= 0 || rounds > 10000000) return false;
                var made = Convert.ToHexString(Derive(password, Convert.FromHexString(parts[2]), rounds)).ToLowerInvariant();
                return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(made), System.Text.Encoding.UTF8.GetBytes(parts[3]));
            }
            catch (Exception) { return false; }
        }
        static byte[] Derive(string password, byte[] salt, int rounds) =>
            System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(System.Text.Encoding.UTF8.GetBytes(password), salt, rounds, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
        // 64 letters nobody can guess: what a person carries after signing in.
        public static string Token() => Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        // A signature the way a JWT carries it (ES256: ECDSA on P-256 over SHA-256), so anyone holding the public key can check it.
        // A new private key, 64 hex letters. Keep it where only the program reads it.
        public static string SigningKey()
        {
            using var key = System.Security.Cryptography.ECDsa.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
            return Convert.ToHexString(key.ExportParameters(true).D!).ToLowerInvariant();
        }
        // Its public half as "x.y": the two values a JWK holds. "" when the key is not one.
        public static string PublicKey(string key)
        {
            try { using var ec = Private(key); var q = ec.ExportParameters(false).Q; return Base64Url(q.X!) + "." + Base64Url(q.Y!); }
            catch (Exception) { return ""; }
        }
        // The signature of a text: 64 bytes as base64url. "" when the key is not one.
        public static string Sign(string key, string text)
        {
            try { using var ec = Private(key); return Base64Url(ec.SignData(System.Text.Encoding.UTF8.GetBytes(text), System.Security.Cryptography.HashAlgorithmName.SHA256)); }
            catch (Exception) { return ""; }
        }
        // Did the holder of this public key sign this text? False for anything malformed.
        public static bool Signed(string publicKey, string text, string signature)
        {
            try
            {
                var halves = publicKey.Split('.');
                if (halves.Length != 2) return false;
                using var ec = System.Security.Cryptography.ECDsa.Create(new System.Security.Cryptography.ECParameters
                {
                    Curve = System.Security.Cryptography.ECCurve.NamedCurves.nistP256,
                    Q = new System.Security.Cryptography.ECPoint { X = FromBase64Url(halves[0]), Y = FromBase64Url(halves[1]) },
                });
                var raw = FromBase64Url(signature);
                return raw.Length == 64 && ec.VerifyData(System.Text.Encoding.UTF8.GetBytes(text), raw, System.Security.Cryptography.HashAlgorithmName.SHA256);
            }
            catch (Exception) { return false; }
        }
        // A text as base64url without padding, the form of each part of a JWT. And back; "" when it is not one.
        public static string Encode(string text) => Base64Url(System.Text.Encoding.UTF8.GetBytes(text));
        public static string Decode(string text) { try { return new System.Text.UTF8Encoding(false, true).GetString(FromBase64Url(text)); } catch (Exception) { return ""; } }
        static System.Security.Cryptography.ECDsa Private(string key)
        {
            if (key.Length != 64) throw new FormatException();
            // The public point is worked out from the private number, so a key is one value to keep.
            using var whole = System.Security.Cryptography.ECDiffieHellman.Create(new System.Security.Cryptography.ECParameters { Curve = System.Security.Cryptography.ECCurve.NamedCurves.nistP256, D = Convert.FromHexString(key) });
            return System.Security.Cryptography.ECDsa.Create(whole.ExportParameters(true));
        }
        static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        static byte[] FromBase64Url(string text) => Convert.FromBase64String(text.Replace('-', '+').Replace('_', '/') + new string('=', (4 - text.Length % 4) % 4));
        // SHA-256 of a text, as 64 letters: keep this of a token, and a stolen database signs nobody in.
        // HMAC-SHA256 with a key given as hex, as hex: what S3 and Azure sign requests with. Hex turns a text into the
        // hex of its bytes, for the first key of a chain; the other two carry a key or a signature to and from base64.
        public static string Hmac(string keyHex, string text) => Convert.ToHexString(System.Security.Cryptography.HMACSHA256.HashData(Convert.FromHexString(keyHex), System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        public static string Hex(string text) => Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(text)).ToLowerInvariant();
        public static string HexToBase64(string hex) => Convert.ToBase64String(Convert.FromHexString(hex));
        public static string Base64ToHex(string text) { try { return Convert.ToHexString(Convert.FromBase64String(text)).ToLowerInvariant(); } catch (Exception) { return ""; } }
        public static string Digest(string text) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    public static class Clock
    {
        public static int Seconds() => (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();   // seconds since 1970, the same everywhere
    }

    // A file as text, to carry a picture inside JSON.
    // Pictures made smaller: `Pictures.Fit("in.jpg", "out.webp", 320, 320, "webp")` reads a PNG, JPEG, GIF, WebP or BMP and
    // writes it as "png", "jpeg" or "webp", fitted inside that size, keeping its shape, never made larger. Gives "WxH",
    // the size written, or "" when it cannot be done.
    // ponytail: the native program only, with Blood's own image package. On .NET this gives "": .NET has no picture
    // code of its own that runs everywhere, and a library for it is a dependency nobody has asked for yet.
    public static class Pictures
    {
        public static string Fit(string from, string to, int width, int height, string format) => "";
    }

    public static class Files
    {
        public static string ToBase64(string file) { try { return Convert.ToBase64String(System.IO.File.ReadAllBytes(file)); } catch (Exception) { return ""; } }   // "" when it cannot be read
        public static bool FromBase64(string file, string text) { try { System.IO.File.WriteAllBytes(file, Convert.FromBase64String(text)); return true; } catch (Exception) { return false; } }
    }

    // PostgreSQL. The rows come back as JSON: [{"id":7,"name":"Ana"}, ...], read with Json.
    //   var rows = Sql.Query("postgres://user:password@host:5432/database", "select id, name from people where team = $1", new[] { "red" });
    // $1, $2... take the values, as texts: write $1::int where a number is meant. Whole numbers, floats and numerics,
    // true and false, json and jsonb go into the rows as they are; anything else, a date too, is a text.
    // Under .NET this needs the Npgsql package in the project; built by Sangre it uses Blood's pg package.
    public static class Sql
    {
        // The rows, or "" when the statement failed. A statement that returns nothing gives [].
        public static string Query(string database, string sql, string[] values) => Ask(database, sql, values).Rows;
        // The same with the error: "" when there is none; for one from the server, its code and message.
        public static (string Error, string Rows) Ask(string database, string sql, string[] values)
        {
            System.Data.Common.DbConnection connection;
            try
            {
                var address = new Uri(database);
                var user = address.UserInfo.Split(':');
                var type = Type.GetType("Npgsql.NpgsqlConnection, Npgsql") ?? throw new InvalidOperationException("add the Npgsql package to the project");
                connection = (System.Data.Common.DbConnection)Activator.CreateInstance(type, $"Host={address.Host};Port={(address.Port < 0 ? 5432 : address.Port)};Username={Uri.UnescapeDataString(user[0])};Password={(user.Length > 1 ? Uri.UnescapeDataString(user[1]) : "")};Database={address.AbsolutePath.TrimStart('/')};Pooling=false")!;
            }
            catch (Exception e) { return ("address: " + e.Message, ""); }
            using (connection)
            {
                try { connection.Open(); } catch (Exception) { return ("the database could not be reached", ""); }
                try
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.GetType().GetProperty("AllResultTypesAreUnknown")!.SetValue(command, true);   // every value as the server writes it
                    foreach (var value in values)
                    {
                        var parameter = command.CreateParameter();
                        parameter.Value = value;
                        parameter.GetType().GetProperty("NpgsqlDbType")!.SetValue(parameter, Enum.Parse(parameter.GetType().GetProperty("NpgsqlDbType")!.PropertyType, "Unknown"));
                        command.Parameters.Add(parameter);
                    }
                    using var reader = command.ExecuteReader();
                    var oidOf = reader.GetType().GetMethod("GetDataTypeOID")!;
                    var rows = new System.Collections.Generic.List<string>();
                    while (reader.Read())
                    {
                        var cells = new System.Collections.Generic.List<string>();
                        for (var i = 0; i < reader.FieldCount; i++)
                        {
                            var oid = (uint)oidOf.Invoke(reader, new object[] { i })!;
                            var text = reader.IsDBNull(i) ? null : reader.GetString(i);
                            cells.Add(Json.Quote(reader.GetName(i)) + ":" + (text == null ? "null"
                                : oid == 16 ? (text == "t" ? "true" : "false")
                                : oid is 114 or 3802 ? text
                                : oid is 20 or 21 or 23 or 26 or 700 or 701 or 1700 && text is not ("NaN" or "Infinity" or "-Infinity") ? text
                                : Json.Quote(text)));
                        }
                        rows.Add("{" + string.Join(",", cells) + "}");
                    }
                    return ("", "[" + string.Join(",", rows) + "]");
                }
                catch (System.Data.Common.DbException e) { return (e.GetType().GetProperty("SqlState")?.GetValue(e) is string code ? $"{code}: {e.GetType().GetProperty("MessageText")?.GetValue(e)}" : "the database could not be reached", ""); }
            }
        }
    }

    // Objects that save themselves. A class with `: Persistent` and public fields (text, whole numbers, decimal numbers,
    // bool) is a collection of the store at the session's address, named as the class in small letters; each object is
    // a document with the same field names, so a criteria reads `Seats >= 10`. Sangre writes this class out for each of
    // your classes when it builds; under .NET it looks at the fields as the program runs.
    public class Persistent { public long Id; }   // 0 until the object is saved
    public sealed class Session
    {
        readonly string at;
        public Session(string address) { at = address; }   // "app://data" with Http.Local, or a server's address
        static string Place<T>() => typeof(T).Name.ToLowerInvariant();
        static System.Reflection.FieldInfo[] Fields<T>() => Array.FindAll(typeof(T).GetFields(), f => !f.IsStatic && f.Name != "Id");
        static T Read<T>(string doc) where T : Persistent, new()
        {
            var o = new T { Id = (long)Json.Number(doc, "id") };
            foreach (var f in Fields<T>())
                f.SetValue(o, f.FieldType == typeof(string) ? Json.Text(doc, f.Name) : f.FieldType == typeof(bool) ? Json.Raw(doc, f.Name) == "true"
                    : Convert.ChangeType(Json.Number(doc, f.Name), f.FieldType));
            return o;
        }
        public void Save<T>(T o) where T : Persistent   // adds it and gives it its Id, or replaces what was saved under that Id
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var f in Fields<T>())
                parts.Add(Json.Quote(f.Name) + ":" + (f.GetValue(o) is var v && v is string text ? Json.Quote(text) : v is bool yes ? (yes ? "true" : "false")
                    : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)));
            var json = "{" + string.Join(",", parts) + "}";
            if (o.Id == 0) o.Id = (long)Json.Number(Http.Post($"{at}/{Place<T>()}", json), "id");
            else Http.Send("PUT", $"{at}/{Place<T>()}/{o.Id}", new string[0], json);
        }
        public void Delete<T>(T o) where T : Persistent { Http.Send("DELETE", $"{at}/{Place<T>()}/{o.Id}", new string[0], ""); o.Id = 0; }
#nullable enable
        public T? Find<T>(long id) where T : Persistent, new() => Http.Get($"{at}/{Place<T>()}/{id}") is var doc && doc == "" ? null : Read<T>(doc);
#nullable restore
        public System.Collections.Generic.List<T> Query<T>(string criteria) where T : Persistent, new()   // "" is all of them
        {
            var docs = Http.Get($"{at}/{Place<T>()}" + (criteria == "" ? "" : "?where=" + (at.StartsWith("http") ? Http.Escape(criteria) : criteria)));   // a server wants it escaped, a store inside the program does not
            var found = new System.Collections.Generic.List<T>();
            for (var i = 0; i < Json.Count(docs, ""); i++) found.Add(Read<T>(Json.Raw(docs, i.ToString())));
            return found;
        }
    }

    // Reads JSON by path: "name", "items.0.price"; "" is the whole text. Nothing here throws: what is not there is "", 0 or empty.
    public static class Json
    {
        static System.Text.Json.JsonElement? At(string json, string path)
        {
            try
            {
                var at = System.Text.Json.JsonDocument.Parse(json).RootElement;
                foreach (var seg in path.Split('.'))
                {
                    if (seg == "") continue;
                    // A step that starts with a digit is a place in a list; in an object it is a name like any other ("42", "9f3a").
                    if (char.IsDigit(seg[0]) && at.ValueKind != System.Text.Json.JsonValueKind.Object) { if (at.ValueKind != System.Text.Json.JsonValueKind.Array || int.Parse(seg) >= at.GetArrayLength()) return null; at = at[int.Parse(seg)]; }
                    else if (at.ValueKind != System.Text.Json.JsonValueKind.Object || !at.TryGetProperty(seg, out at)) return null;
                }
                return at;
            }
            catch (Exception) { return null; }
        }
        public static string Raw(string json, string path) => At(json, path)?.GetRawText() ?? "";   // that part, still as JSON
        public static string Text(string json, string path) => At(json, path) is not { } e || e.ValueKind == System.Text.Json.JsonValueKind.Null ? ""
            : e.ValueKind == System.Text.Json.JsonValueKind.String ? e.GetString()! : e.GetRawText();
        public static double Number(string json, string path) => At(json, path) is { ValueKind: System.Text.Json.JsonValueKind.Number } e ? e.GetDouble() : 0;
        public static bool Has(string json, string path) => At(json, path) != null;
        public static int Count(string json, string path) => At(json, path) is not { } e ? 0   // items of a list, or fields of an object
            : e.ValueKind == System.Text.Json.JsonValueKind.Array ? e.GetArrayLength()
            : e.ValueKind == System.Text.Json.JsonValueKind.Object ? System.Linq.Enumerable.Count(e.EnumerateObject()) : 0;
        public static System.Collections.Generic.List<string> Keys(string json, string path)
        {
            var keys = new System.Collections.Generic.List<string>();
            if (At(json, path) is { ValueKind: System.Text.Json.JsonValueKind.Object } e) foreach (var field in e.EnumerateObject()) keys.Add(field.Name);
            return keys;
        }
        // A filter written as text, tested against one document:
        //   team = 'red' and (seats >= 10 or not active = true)     name contains 'an'     [address.city] != 'Lima'
        // Words: and, or, not, contains, startswith, endswith. Values: 'text' ('' is one quote), a number, true, false,
        // null. A field that is not in the document equals nothing: only != is true for it. "" matches everything.
        public static bool Matches(string json, string criteria)
        {
            var t = Tokens(criteria);
            if (t.Count == 0) return true;
            var at = 0;
            return Or(json, t, ref at);
        }
        static System.Collections.Generic.List<string> Tokens(string text)
        {
            var o = new System.Collections.Generic.List<string>();
            var i = 0;
            while (i < text.Length)
            {
                var c = text[i];
                if (c is ' ' or '\t' or '\n' or '\r') { i++; continue; }
                if (c == '\'')
                {
                    var quoted = new System.Text.StringBuilder("'");
                    for (i++; i < text.Length; i++)
                    {
                        if (text[i] != '\'') { quoted.Append(text[i]); continue; }
                        if (i + 1 < text.Length && text[i + 1] == '\'') { quoted.Append('\''); i++; continue; }
                        break;
                    }
                    i++;
                    o.Add(quoted.ToString());
                    continue;
                }
                if (c is '(' or ')') { o.Add(c.ToString()); i++; continue; }
                var start = i;
                if (c is '=' or '!' or '<' or '>')
                {
                    for (i++; i < text.Length && text[i] is '=' or '>'; i++) { }
                    o.Add(text.Substring(start, i - start));
                    continue;
                }
                if (c == '[')
                {
                    while (i < text.Length && text[i] != ']') i++;
                    o.Add(text.Substring(start + 1, i - start - 1));
                    i++;
                    continue;
                }
                while (i < text.Length && !(text[i] is ' ' or '\t' or '\n' or '\r' or '(' or ')' or '=' or '!' or '<' or '>' or '\'')) i++;
                o.Add(text.Substring(start, i - start));
            }
            return o;
        }
        static bool Test(string doc, string field, string op, string value)
        {
            if (At(doc, field) is not { } e) return op is "!=" or "<>";
            int order;
            if (value.StartsWith("'"))
            {
                var (have, want) = (Text(doc, field), value.Substring(1));
                if (op == "contains") return have.Contains(want, StringComparison.Ordinal);
                if (op == "startswith") return have.StartsWith(want, StringComparison.Ordinal);
                if (op == "endswith") return have.EndsWith(want, StringComparison.Ordinal);
                order = Math.Sign(string.CompareOrdinal(have, want));
            }
            else if (value.ToLowerInvariant() is "true" or "false" or "null") order = e.GetRawText() == value.ToLowerInvariant() ? 0 : 1;
            else
            {
                if (!double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var want)) return false;
                if (e.ValueKind != System.Text.Json.JsonValueKind.Number) return false;
                order = e.GetDouble().CompareTo(want);
            }
            return op switch { "=" or "==" => order == 0, "!=" or "<>" => order != 0, "<" => order < 0, "<=" => order <= 0, ">" => order > 0, ">=" => order >= 0, _ => false };
        }
        static bool One(string doc, System.Collections.Generic.List<string> t, ref int at)
        {
            if (at < t.Count && t[at].ToLowerInvariant() == "not") { at++; return !One(doc, t, ref at); }
            if (at < t.Count && t[at] == "(")
            {
                at++;
                var inner = Or(doc, t, ref at);
                if (at < t.Count && t[at] == ")") at++;
                return inner;
            }
            if (at + 2 >= t.Count) { at = t.Count; return false; }
            at += 3;
            return Test(doc, t[at - 3], t[at - 2].ToLowerInvariant(), t[at - 1]);
        }
        static bool And(string doc, System.Collections.Generic.List<string> t, ref int at)
        {
            var result = One(doc, t, ref at);
            while (at < t.Count && t[at].ToLowerInvariant() == "and") { at++; var right = One(doc, t, ref at); result = result && right; }
            return result;
        }
        static bool Or(string doc, System.Collections.Generic.List<string> t, ref int at)
        {
            var result = And(doc, t, ref at);
            while (at < t.Count && t[at].ToLowerInvariant() == "or") { at++; var right = And(doc, t, ref at); result = result || right; }
            return result;
        }
        public static string Bytes(string text) => "[" + string.Join(",", System.Text.Encoding.UTF8.GetBytes(text)) + "]";   // "hi" -> [104,105]
        public static string FromBytes(string list) { try { return System.Text.Encoding.UTF8.GetString(Array.ConvertAll(System.Text.Json.JsonSerializer.Deserialize<int[]>(list)!, n => (byte)n)); } catch (Exception) { return ""; } }
        public static string Quote(string text) => System.Text.Json.JsonSerializer.Serialize(text, new System.Text.Json.JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });   // text as a JSON string, quotes included
    }

    public delegate void Update<TState, TMsg>(ref TState state, TMsg msg);
    public delegate void UpdateWith<TState, TMsg>(ref TState state, TMsg msg, Value value);

    public static class App
    {
        // Opens one window. `draw` describes the window from the state; `update` changes the state for a message.
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, Update<TState, TMsg> update) where TMsg : Enum { }
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, UpdateWith<TState, TMsg> update) where TMsg : Enum { }
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, UpdateWith<TState, TMsg> update, Layout layout) where TMsg : Enum { }
        // The same, and `tick` is sent to `update` every `everyMs` milliseconds: for a clock, or to ask a server for news.
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, UpdateWith<TState, TMsg> update, Layout layout, TMsg tick, int everyMs) where TMsg : Enum { }
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, Update<TState, TMsg> update, Layout layout, TMsg tick, int everyMs) where TMsg : Enum { }
        public static void Run<TState, TMsg>(string title, int width, int height, TState state,
            Action<TState, View> draw, Update<TState, TMsg> update, Layout layout) where TMsg : Enum { }
    }
}
