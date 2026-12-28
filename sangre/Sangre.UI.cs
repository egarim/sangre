// The C# face of Blood's native UI library. Sangre reads these declarations to type-check
// your program and replaces every call with the Blood equivalent, so the bodies are empty:
// a UI program runs only as a Sangre native build, not on .NET.
using System;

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

    public enum Layout { Edge }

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
        public void Select<TMsg>(string placeholder, string[] options, int selected, bool open, TMsg toggle, TMsg pick, int number) where TMsg : Enum { }   // `toggle` carries it in value.Number, `pick` in value.Change
        public void Radio<TMsg>(string[] labels, int selected, TMsg msg) where TMsg : Enum { }                  // one of several, one under the other; a click sends value.Number
        public void Segments<TMsg>(string[] labels, int selected, int width, TMsg msg) where TMsg : Enum { }    // one of several, side by side in one strip
        public void Select<TMsg>(string placeholder, string[] options, int selected, bool open, TMsg toggle, TMsg pick) where TMsg : Enum { }   // a dropdown: `toggle` opens and closes it, `pick` carries value.Number; -1 is nothing chosen
        public void Slider<TMsg>(string label, int value, int min, int max, TMsg msg) where TMsg : Enum { }     // whole numbers; dragging sends value.Number
        public void Area<TMsg>(string label, string text, int height, TMsg msg) where TMsg : Enum { }           // a Field with a height, for longer text
        public void Dialog<TMsg>(bool open, string title, TMsg close, Action<View> body) where TMsg : Enum { }  // a box over the dimmed window; Escape or a click outside sends `close`
        public void Cells<TMsg>(string[] texts, int[] widths, bool header, TMsg msg, int number) where TMsg : Enum { }   // a header row you can click, to sort
        public void Callout(Tone tone, string title, string message) { }   // a coloured note: Neutral and Accent are "information"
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
                    if (char.IsDigit(seg[0])) { if (at.ValueKind != System.Text.Json.JsonValueKind.Array || int.Parse(seg) >= at.GetArrayLength()) return null; at = at[int.Parse(seg)]; }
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
    }
}
