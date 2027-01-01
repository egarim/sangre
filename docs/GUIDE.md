# Guide

## Setup

You need a Mac with Apple silicon, the .NET 10 SDK, the Xcode Command Line Tools and the
[Blood compiler](https://github.com/anomalyco/blood#get-started) in `~/.blood`.

```bash
./test.sh        # builds the three samples and compares them with .NET
```

## Build a file

```bash
./sangre.sh build MyApp.cs      # the result is in out/myapp/
```

| The file has | You get | Sample |
| --- | --- | --- |
| a `static void Main()` | a native program, `out/<name>/<name>` | [Hello.cs](../sample/Hello.cs) |
| a `Main` that calls `App.Run` | a native window app | [Counter.cs](../sample/Counter.cs) |
| no `Main` | a native library and `Native.g.cs`, the C# code to call it from .NET | [Logic.cs](../sample/Logic.cs) |
| no `Main`, built with `--wasm` | WebAssembly for a web page | [maze](../sample/maze) |

Give `sangre build` a folder instead of a file and it builds every `.cs` file in it as one program, as in
[sample/shop](../sample/shop). The templates build their folder, so a new file in the project is picked up by itself.

The Blood that Sangre wrote is in `out/<name>/lib.blood`. Read it when you want to know what happened.

## A console program

```csharp
using System;

static class Demo
{
    static int Sum(int[] xs)
    {
        var total = 0;
        foreach (var x in xs) total += x;
        return total;
    }

    static void Main()
    {
        int[] xs = { 1, 2, 3 };
        Console.WriteLine($"sum = {Sum(xs)}");
    }
}
```

## A window

A window app has four parts.

| Part | In C# | What it is |
| --- | --- | --- |
| State | a `struct` | What the window shows |
| Messages | an `enum` | What the user can do |
| Draw | `static void Draw(State s, View v)` | Describes the window from the state |
| Update | `static void On(ref State s, Msg msg)` | Changes the state for one message |

`Main` is one line: `App.Run<State, Msg>("Title", 320, 160, new State(), Draw, On);`. Write the two types out; C# cannot
find them by itself.

The things you can put in a window, from [Sangre.UI.cs](../sangre/Sangre.UI.cs). [CONTROLS.md](CONTROLS.md) shows
each of them in a picture. A container's body is `x => { ... }`, or one control as `x => x.Label("...")`.

| Call | What it draws |
| --- | --- |
| `v.Label(text)` | A line of text |
| `v.Title(text)` | A heading |
| `v.Hero(text)` | One very large line, for the number that matters |
| `v.Muted(text)` | Small, quiet text |
| `v.Badge(text, Tone.Ok)` | A small coloured chip: `Neutral`, `Accent`, `Ok`, `Warn`, `Danger` |
| `v.Progress(value, width)` | A bar; `value` goes from 0 to 1 |
| `v.Divider()` | A thin line |
| `v.Card(title, subtitle, c => { ... })` | A rounded box around its content; empty strings leave the header out |
| `v.Button(label, msg, Kind.Danger)` | A button in another style: `Primary`, `Secondary`, `Ghost`, `Danger` |
| `v.Button(label, msg)` | A button that sends `msg` |
| `v.Switch(label, on, msg)` | A switch that shows `on` and sends `msg` |
| `v.Row(r => { ... })` | Its content side by side |
| `v.Column(c => { ... })` | Its content one under the other |
| `v.Space()` | Pushes what follows to the far end |
| `v.Button(label, msg, number)` | A button whose message carries a number |
| `v.Item(label, selected, msg, number)` | One row of a list, as wide as its column; the message carries `number` |
| `v.Field(label, text, msg)` | A text field; each change sends `msg` carrying the new text |
| `v.Secret(label, text, msg)` | A field for a password: a star for each letter. Typing and deleting at the end work; any other change starts the text over |
| `v.Tabs(labels, selected, msg)` | A strip of tabs; a click sends `msg` carrying the tab's number |
| `v.Code(text)` | A line in a fixed-width font |
| `v.Editor(lines, msg)` | A `List<string>` you can type in, one line each; see below |
| `v.Property(name, value, typed, entered)` | A property grid row whose value can be typed over; Enter sends `entered` |
| `v.Editor(lines, msg, mark, tone, top, caret, Pieces)` | The same in colour. Only line `caret` is a field you type in; the others are drawn from `Pieces(line)`, a static method of yours that gives kind, text, kind, text... (`k` keyword, `t` type, `s` string, `c` comment, `n` number, `""` plain). A click on a line or an arrow key sends `msg` with `Change` 3 and the line in `Number`: put it in `caret` |
| `v.Editor(lines, msg, mark, tone, top, caret, Pieces, opens)` | The same for comments and strings over several lines: `opens[i]` says what line `i` starts inside (your own numbers), and it is handed on as `Pieces(line, open)`. When the program moves `caret` (a jump to an error), the keyboard goes to that line |
| `v.Editor(lines, msg, mark, tone, top)` | The same, with line `mark` tinted (`-1` for none) and drawing started at line `top`, for a jump to an error or a search hit |
| `v.Scroll(s => { ... })` | Content that scrolls; takes the height that is left |
| `v.Scroll(height, s => { ... })` | Content that scrolls, in a fixed height |
| `v.Split(r => { ... })` | A row as tall as the window, for panels side by side |
| `v.Panel(width, p => { ... })` | A side column of fixed width with its own background |
| `v.Fill(c => { ... })` | A column that takes the space that is left |
| `v.Item(label, selected, msg, number, indent)` | A tree row, pushed in by `indent` levels |
| `v.Tab(label, selected, msg, number)` | One document tab; put several in a `Bar` |
| `v.Bar(b => { ... })` | A toolbar strip |
| `v.Header(text)`, `v.Status(text)` | The caption of a tool window; the blue strip at the bottom |
| `v.Property(name, value)`, `v.Category(text)` | One row of a property grid; a group title inside it |
| `v.Tool(label, msg)`, `v.Tool(label, msg, Tone.Ok)` | A flat toolbar button; in a colour |
| `v.Item(Tone.Ok, icon, label, selected, msg, number, indent)` | A tree row whose icon has its own colour |
| `v.Cells(texts, widths)` | One row of a table. Add `true` for the header row, or `msg, number` for a row you can click. The two arrays are written in place, or worked out beforehand when the columns come from data |
| `v.Dock(width, d => { ... })`, `v.Pane(p => { ... })` | A docked tool column; the column that takes the rest |
| `v.Split(Layout.Edge, r => { ... })` | Panels side by side with no gap between them |
| `v.Menu(titles, open, msg)` | The row of menu titles. A click sends the title's place, or -1 when it was open |
| `v.Popup(open, left, top, width, close, number, p => { ... })` | A panel floating over the window: a menu's list, a dialog. A click outside it, or Escape, sends `close` |
| `v.MenuItem(text, keys, msg)` | One row of a menu, with its keys shown at the right |
| `v.Shortcut("Cmd+S", msg)` | A key that works wherever the caret is: `Cmd`, `Shift`, `Alt`, a letter, `F5`, `Enter` |
| `v.Layers(l => { ... })` | Children lying over each other: the page first, then its `Popup`s |

Pass `Layout.Edge` as the last argument of `App.Run` and the content reaches the window's edges, as a tool with docked
panels wants. The state argument of `App.Run` can be a call, such as `Start()`, that loads what the window shows first.

An `Editor` sends its message for every change, with `value.Number` as the line and `value.Change` saying what happened:
0 means the line now reads `value.Text`, 1 means add an empty line after it, 2 means remove it, 3 means nothing changed.
The update method applies that to its list, as [Studio.cs](../sample/Studio.cs) does. Enter adds a line below, Backspace
on an empty line removes it, and the up and down arrows move between lines. It is built from one text field per line, so
Enter cannot split a line at the caret and a selection cannot span lines.

A message that carries something needs the longer update method: `static void On(ref State s, Msg msg, Value value)`.
`value.Number` is the row or tab that was picked and `value.Text` is what was typed. The state can be a class, with
lists and dictionaries in it, and the update method can read and write files. Controls drawn in a `for` or `foreach`
loop work. See [Browser.cs](../sample/Browser.cs), a file browser in about ninety lines.

A window app runs only as a native build. On .NET these calls do nothing.

## A library for a .NET app

Public static methods of a file without `Main` become native functions. Sangre also writes `Native.g.cs`, with a class of
the same name in the namespace `BloodNative`. See [host/](../host/) for a project that uses it.

Only numbers and `bool` can cross between .NET and the library for now.

## A program for Linux

`sangre build sample/server --target linux-x64` builds a console program for Linux on this Mac:
`out/server/server.linux-x64`, beside the Mac's own. Copy that one file to the Linux machine and run it. Linking
needs Linux's own system libraries, which `tools/linux-sysroot.sh <ssh host>` copies once (about 8 MB) from a Linux
x64 machine that has gcc, and `lld` here (`brew install lld`). The program needs the C library of that machine or a
newer one. Servers, the store, `Session` and sync work there; windows on screen do not.

## A program for Windows

`sangre build sample/server --target windows-x64` builds `out/server/server.exe` on this Mac. Copy that one file
to a Windows machine and run it: it needs nothing installed there. The Mac needs MinGW-w64 and LLVM's clang once
(`brew install mingw-w64 llvm`). Servers (`Http.Serve` and `Http.ServeMany`), the store, `Session` and sync work
there. A window program builds too (`sangre build sample/Counter.cs --target windows-x64`): it draws with
Direct3D 12 and Windows' own fonts, so its text is not placed exactly as on the Mac; `tools/pixels.sh` counts the
difference between two pictures. `sample/sync/demo.cmd` is the sync demo for Windows.

## A window in a browser

`sangre build sample/Counter.cs --target web` builds the same window for a browser: the folder `out/counter/web`
holds `surface.wasm` (the program), Blood's host scripts, the shader and `index.html`. Serve that folder from
`localhost` or over HTTPS and open it (`python3 -m http.server --directory out/counter/web`); the browser needs
WebGPU. The window fills the page. Blood draws it, and keeps a real button or text field behind each control for
the keyboard and for screen readers.

In the page the window can do three things outside itself, both through the page (`page.js` in that folder):

- **Ask a server.** `Http.Get`, `Post`, `Send` and `Ask` work as on the desktop: the call waits for the answer. The
  browser's own rules apply, so a server other than the page's own must allow the page (CORS), and a status of 0
  means the browser refused or the server was not reached.
- **Read a setting.** `Environment.GetEnvironmentVariable("NAME")` gives what the page was opened with
  (`?NAME=value`), or what a script put in `window.sangreSettings` before the program started.
- **Make random keys.** `Secret.Token()` takes its bytes from the browser's own source.

Files, folders, other programs, the console, the store and pictures are not there, and the build says so. Mark what
is only for the desktop with `#if !SANGRE_WEB` ... `#endif` (and what is only for the browser with `#if SANGRE_WEB`):
the browser build leaves it out before anything is checked.
`Http.Upload` and `Http.Download` answer status 0. Of the samples, Counter, Team, Fetch, Form, Gallery and Schema
build. A text field is one line. Text is measured by an average letter width, so it is not placed exactly as on the Mac.

## A window in a terminal

`sangre build sample/Greet.cs --target terminal` builds the same window as a program that draws in a terminal:
`out/greet/terminal/greet`. Nothing else is needed to run it, over SSH too. Blood's `tui` package draws it in
whole letters; your `Draw` and `On` are the ones the desktop window uses.

- **Scrolling:** Page Down and Page Up move a `Scroll` ten rows, the mouse wheel three; it stops at the end.
- **Keys:** Tab and Shift-Tab move between controls, Enter or Space presses one, letters go to the text field that
  has the keyboard, at its caret; Left, Right, Home and End move the caret, Backspace and Delete take a letter
  off, a paste goes in as one line of plain letters, Ctrl-C ends the program. A click works where the terminal
  reports the mouse.
- **What is drawn today:** `Label`, `Title`, `Hero`, `Muted`, `Code`, `Badge`, `Divider`, `Space`, `Button`, `Item`,
  `Switch`, `Checkbox`, `Field`, `Secret`, `Callout`, `Card`, `Row`, `Column`, `Tabs`, `Page`, `Split`, `Panel`,
  `Fill` and `Scroll`; the pieces of a tool window: `Bar`, `Tool`, `Dock`, `Pane`, `Layers`, `Header`, `Status`,
  `Category`, `Property` (the kind that is only read) and `Cells`; `Select`, whose list opens in place below it and
  pushes the rest down; and `Dialog`, a box over everything that keeps the keyboard until it is answered. Any other
  control stops the build with its name and line.
- **Limits today:** a field is one line and does not select text; a `Scroll` does not follow Tab
  to a control that is out of view, and two of them side by side move together; no pictures; no message every so often; sizes in points become whole cells.
- **Text is cleaned:** every text goes through the terminal package's cleaning before it is drawn, so text from a
  server or a file cannot send commands to the terminal.

`tools/terminal-frame.py <program> <keys> [columns rows]` runs such a program in a terminal of its own, types the
keys and prints the screen as text. `test.sh` uses it; it is also how to look at a screen without a person.

## A library for a web page

`sangre build sample/maze --wasm` builds the same kind of library as WebAssembly: `out/maze/maze.wasm`. It needs
`wasm-ld` (`brew install lld`). A page loads the file and calls the public static methods by name; as above, only
numbers and `bool` cross, and nothing is kept between two calls, so the page holds the state. The file asks nothing of
the page (no imports). [sample/maze](../sample/maze) is a maze you walk through: the C# says what each column of the
screen shows and `index.html` paints it. To try it, copy `index.html` next to `maze.wasm` and serve that folder
(`python3 -m http.server`); a page opened as a file cannot fetch the `.wasm`.

**The page's memory.** A public method may also take a `Span<int>` (or a span of another number type): memory the
caller owns. From a page that is two arguments, where it starts and how many numbers it holds; under .NET an array
does. The C# reads and writes it with `screen[i]` and `screen.Length`, and what it writes stays there, so a span is
also where to keep something from one call to the next. [sample/maze3d](../sample/maze3d) paints all 640 x 480
pixels of a maze this way and keeps where you stand after the last pixel. A span is a parameter only: not a
field, not a local, not a return value.

**Small files.** With Binaryen installed (`brew install binaryen`), `--wasm` also removes everything the public
methods cannot reach (Blood's allocator and error reports, mostly) and squeezes the rest. The maze goes from 2,809
bytes to 895 and maze3d from 3,431 to 1,530. Without Binaryen the file is the same, only bigger.

## The C# that works today

- Static methods, recursion, calls between methods in the same file, `ref` parameters.
- `sbyte` to `ulong`, `float`, `double`, `bool`, with C#'s own conversions, casts and overflow that wraps.
- `string`: literals, `+`, `+=`, `$"..."`, `==`, `.Length`, `Contains`, `StartsWith`, `EndsWith`, `Trim`, `Replace`.
- Arrays of one dimension: `new T[n]`, `{ a, b }`, `[a, b]`, an index, `.Length`, `foreach`.
- `List<T>`: `new List<T>()`, `new List<T> { a, b }`, `Add`, `Insert`, `RemoveAt`, `Remove`, `Contains`, `IndexOf`, `Sort`,
  `Reverse`, `Clear`, `.Count`, an index, `foreach`. See [Lists.cs](../sample/Lists.cs).
- `Dictionary<K, V>`: `new Dictionary<K, V>()`, `d[key]`, `d[key] = value`, `d[key] += n`, `d[key]++`, `Add`, `ContainsKey`,
  `Remove`, `Clear`, `.Count`, `foreach` over the dictionary, its `.Keys` or its `.Values`. See [Words.cs](../sample/Words.cs).
- Files: `File.ReadAllText`, `ReadAllLines`, `WriteAllText`, `AppendAllText`, `Exists`, `Delete`.
- Folders and programs: `Directory.GetFiles(folder)` and `GetDirectories(folder)` (sorted by name), `Directory.Exists`,
  `CreateDirectory`, `GetCurrentDirectory`, and `Shell.Run(program, args)` from `Sangre`, which runs a program, waits,
  and gives back what it printed. `const` fields.
- Paths: `Path.GetFileName`, `GetExtension`, `GetFileNameWithoutExtension`, `Combine`.
- The environment: `Environment.GetEnvironmentVariable(name) ?? fallback`.
- More text: `Split`, `Substring(start)` and `Substring(start, length)`, `IndexOf`, `LastIndexOf`, `ToUpper`, `ToLower`,
  `IndexOf(text, from)`, `TrimStart`, `TrimEnd`, `PadLeft`, `PadRight`, `string.Join`, `string.IsNullOrEmpty`, `int.Parse`, `ToString()` on numbers.
- Classes: fields, auto-properties (`{ get; set; }`), properties with `=>`, one constructor, instance methods,
  `new Order(1)`, `new Customer { Points = 3 }`, objects in fields and in lists. See [Classes.cs](../sample/Classes.cs).
- Inheritance and interfaces: a base class, `abstract`, `virtual` and `override` methods, `base.Method()`,
  `: base(args)` on a constructor, interfaces with methods and plain properties, `x is Circle`, `x is Circle c`
  and a cast `(Circle)x`. Classes joined by a base class or an interface become one Blood struct that carries the
  fields of all of them. Not there: virtual properties, `as`. A wrong cast is not checked.
  See [Shapes.cs](../sample/Shapes.cs).
- LINQ over arrays, lists, a `HashSet` and a dictionary's `Keys` or `Values`: `Where`, `Select`, `Any`, `All`, `Count`, `First`, `FirstOrDefault`, `Sum`, `Max`, `Min`,
  `OrderBy`, `OrderByDescending`, `Take`, `Skip`, `Distinct`, `ToList`, `ToArray`, with `x => expression`. A query
  becomes a loop written before the statement that uses it, so it runs where it is written. A query behind `&&`,
  `||`, `??` or `?:`, or in a loop condition, is refused: give its result a name first. A query result of objects
  can be looped over with `foreach` or read (`First(...).Name`), not kept in a list. See [Queries.cs](../sample/Queries.cs).
- Generic classes of your own: `class Box<T>`, `class Pair<TKey, TValue>`, also one using another (`Stack<T>` giving a
  `Box<T>`), and generic methods: `static T Largest<T>(List<T> items) where T : IComparable<T>`, `Swap<T>(ref T a, ref T b)`.
  Each use becomes its own Blood struct or function (`Box<int>` is `Box_i32`, `Largest<string>` is `Largest_str`).
  Generic methods also work inside generic classes and classes with a base class, also as `virtual`, `abstract`
  and `override` methods and as methods an interface asks for.
- Generic classes with a base class or an interface: `class ListStack<T> : IStack<T>`, `class LoudStack<T> : ListStack<T>`,
  `class Words : ListStack<string>`, `class Tagged<T> : Shape`. Each use (`ListStack<int>`, `ListStack<string>`) is a
  class of its own in the family, so `x is Tagged<int>` tells them apart.
  See [GenericFamilies.cs](../sample/GenericFamilies.cs).
- Tuples: `(int, string)`, named parts `(int Min, int Max)`, `t.Item1`, `t.Min`, `var (a, b) = pair;`,
  `(a, b) = (b, a);`, `foreach (var (name, age) in people)`, `==` and `!=`, as results, parameters, fields, list
  items and dictionary keys. A tuple is a value: `var q = p;` is a copy. Not there: a part that may be null, a tuple
  inside a tuple on the left of `=`, a tuple printed whole in a string.
- `HashSet<T>`: `new HashSet<T>()`, `new HashSet<T> { a, b }`, `new HashSet<T>(listOrSet)`, `Add` (true when it was
  new), `Contains`, `Remove`, `Clear`, `.Count`, `UnionWith`, `IntersectWith`, `ExceptWith`, `Overlaps`, `IsSubsetOf`,
  `SetEquals`, `foreach`, LINQ and `string.Join` over it. The items come in the order they were added. One
  difference from .NET, for `Dictionary` too: after a `Remove`, .NET puts the next new item in the freed place,
  Sangre puts it at the end. C# promises no order for either, so do not rely on it.
- `string.Join(", ", numbers)` works over numbers and booleans as well as strings.
- `new Point(2) { Y = 5 }`: an initializer after a constructor call. The constructor runs first.
  See [Gaps.cs](../sample/Gaps.cs) for these.
- Strings compare and sort as .NET does for plain text: `CompareTo`, `string.Compare`, `list.Sort()` and `OrderBy`
  put "a" before "A" before "b", signs before digits before letters ([Order.cs](../sample/Order.cs) checks every
  pair of a word list against .NET). Letters outside ASCII (ñ, é) go by code point, after all of those.
- `new List<T>(other)` makes a copy.
- `Dictionary`: indexer, `Add`, `Remove`, `Clear`, `ContainsKey`, `ContainsValue`, `Count`, `Keys`, `Values`, `foreach`,
  and now `TryGetValue(key, out var value)`, `GetValueOrDefault`, `TryAdd` and `new Dictionary<string, int> { ["a"] = 1 }`.
  See [Generics.cs](../sample/Generics.cs).
- Switch expressions and patterns: `x switch { < 0 or > 100 => ..., >= 90 => ..., Level.Mid when loud => ..., _ => ... }`
  (the last arm must be `_`), `x is > 5 and < 10`, `x is not 7`, and the same patterns in `case`.
- `StringBuilder`: `Append`, `AppendLine`, `Clear`, `ToString`, `Length`, as a local, a field or a parameter.
- Lambdas and methods as values: `Func<...>`, `Action<...>`, `Predicate<T>` and your own `delegate` types, in a
  variable, a field, a parameter, a list or a dictionary, and as the result of a method. `x => x + by`,
  `x => { ...; return y; }`, `delegate (int a) { ... }`, a method name (`Func<int, int> f = Square;`), `f(x)`,
  `f.Invoke(x)`, `button.Clicked = say;`. A lambda and the method it was made in share the variables it uses, as in
  C#: `Each(items, x => sum += x)` changes `sum`, and a counter kept by a lambda counts (`() => { n++; return n; }`).
  A lambda can use `this` and objects: those classes become shared ones.
  Blood can only keep a function that captures nothing, so Sangre does what the C# compiler does: each lambda
  becomes a function, and its value is a small record of which lambda it is and what it captured.
  Not there: `+=` on delegates (events), a lambda kept as a value inside a generic class or method (make it where
  the types are known and hand it in), another object's method as a value (`obj.Method`; write `x => obj.Method(x)`),
  a .NET method as a value (`int.Parse`; write `s => int.Parse(s)`), a captured list that a lambda changes (put
  it in an object), `ref` and `out` parameters. A delegate that was never given a lambda stops the program when
  called. See [Lambdas.cs](../sample/Lambdas.cs).
- `null`: a local, field, parameter or result declared with `?` (`string?`, `int?`, `Customer?`) can be null.
  `x == null`, `x is null`, `x is not null`, `x ?? other`, `x ??= value`, `x?.Field`, `text?.Length`, `x!`,
  `.HasValue` and `.Value` work. A null prints as nothing in a string. Using a null where a value is needed stops
  the program; C# throws `NullReferenceException`. Something declared without `?` cannot be null: Sangre says so
  with the line. `?.` takes a field or `Length`, not a method call. See [Nulls.cs](../sample/Nulls.cs).
- Exceptions: `throw new SomeException("message")`, `try` / `catch (Type e)` / `catch when (...)` / `finally`, `throw;`,
  your own `class TooHeavy : Exception`. `e.Message` is there; other members of the exception are not. An exception
  nobody catches prints `Unhandled exception. System.X: message` and ends with exit code 134, as .NET does.
  `int.Parse` throws `FormatException` or `OverflowException`. A file that cannot be read is an `IOException` inside
  a `try`. Still a stop without an exception: an index out of range, a missing dictionary key, division by zero.
  `return`, `break` and `continue` are not allowed inside a `try` that has a `finally`. See [Exceptions.cs](../sample/Exceptions.cs).
- Tests: `[Test] public static void Name()` with `Assert.Equal(expected, actual)`, `Assert.True`, `Assert.False`
  from `Sangre`. `sangre test <file.cs | folder>` builds them natively, runs each one and prints `ok` or
  `FAILED file(line): expected 4, got 5  in Class.Test`; the exit code is 1 when one fails. Every test runs, also after a failure.
  See [sample/calc](../sample/calc). xUnit's `[Fact]` and `Assert.Equal/True/False` are read the same way, so an
  ordinary xUnit project runs under `dotnet test` and Visual Studio's Test Explorer, and natively under
  `sangre test`; the test methods must be `static`. See [sample/checks](../sample/checks).
- An app: `sangre app <file.cs | folder> [outdir] --name "My App" --folder Name` builds a window program and wraps it
  in `My App.app` (macOS). Finder starts apps with a bare PATH and in `/`, so the app's launcher adds the usual
  places of dotnet, blood and sangre, and with `--folder` starts in that folder under your home. It has no icon yet.
- Debugging: `sangre debug <file.cs | folder> --break File.cs:12` (more than one `--break` is fine) builds with
  Blood's line tables, runs the program under `lldb` and prints `-- stopped at File.cs(12)` with the variables each
  time that line is reached; a line without a statement means the next one that has one. It needs `lldb` (Xcode's
  command line tools). It does not step, numbers and objects show their values, a string shows as an address and a
  list as its length. In the Studio: mark a line with Find, then Debug > Run to the Marked Line.

  <p align="center"><img src="media/studio-debug.jpg" width="820" alt="Sangre Studio after Debug, Run to the Marked Line: line 24 of Hello.cs is marked, and the Output pane shows 'stopped at sample/Hello.cs(24)' followed by the variables limit = 60 and composite"></p>
- A second name for an object: `var doc = s.Docs[i]; doc.Modified = true;` changes the object in the list, as in C#.
  The name stands for the place `s.Docs[i]`, with `i` taken once. Sangre refuses it when that list is later
  restructured (`Add`, `RemoveAt`, ...) or replaced while the name is in use. See [Names.cs](../sample/Names.cs).
- `enum` with plain members (in a string it prints as its name), `struct` with fields only, `new State { Count = 1 }`.
- `if`, `while`, `for`, `foreach`, `switch` on a variable, `break`, `continue`, `return`, `?:`.
- `Console.Write` and `Console.WriteLine` with one argument. `Math.Abs`, `Math.Min`, `Math.Max`, `Sin`, `Cos`, `Tan`,
  `Atan2`, `Sqrt`, `Pow`, `Floor`, `Ceiling`, `Exp`, `Log`. `Thread.Sleep(milliseconds)`.
- A server: `Http.Get(url)`, `Http.Post(url, json)` and `Http.Send(method, url, headers, body)` from `using Sangre;`
  give the answer's body as text, or `""` when the server could not be reached (`headers` is name, value, name,
  value). They run on Blood's `http` package, with HTTPS. `HttpClient`, `async` and `await` are not supported.
- `Http.Ask(method, url, headers, body)` gives the status too: `var (status, text) = Http.Ask(...)`. 200, 404, ...
  and 0 when the server could not be reached.
- A server inside the program: `Http.Local("app://data", Answer);` once, in `Main`, with
  `static string Answer(string method, string url, string body)`. Every request to an address that starts with the
  prefix goes to `Answer` and never leaves the program; `""` from it is status 404. So data on the machine and data
  on a server are read and written the same way, and moving from one to the other is a change of address. The
  prefix is a constant and the handler a method's name. [sample/web](../sample/web) has a store of JSON documents
  behind it: list, read, add, delete, one file for each collection.
- `Geo.Metres(lng1, lat1, lng2, lat2)` from `Sangre`: metres between two points on the Earth, as PostGIS measures them.
- A ready store: `Http.Local("app://data", Store.Answer);` keeps collections of JSON documents on this machine, in
  Blood's `kv` store. With the address after `app://data`:

  | Request | What it does |
  |---|---|
  | `POST /customers` | Adds the document in the body, numbers it (`"id"`) and returns it. |
  | `GET /customers/7`, `PUT /customers/7`, `DELETE /customers/7` | Reads, replaces, removes one. A `PUT` of a number nobody has adds the document under that number. |
  | `GET /customers` | A list. `?limit=20`, `?skip=40`, `?after=41` (documents numbered above 41), `?order=seats` or `?order=seats desc`, `?team=red`, and `?where=` a criteria text, which goes last. |
  | `GET /shops?near=lng,lat,-89.2182,13.6929,10000` | The documents within 10,000 metres of that point, nearest first, each with `"distanceMetres"` (to the millimetre). The first two names are the fields that hold longitude and latitude; longitude comes first, as in GeoJSON. Distances are on the WGS84 ellipsoid, within a millimetre of PostGIS's `ST_Distance`. A document without two numbers there has no place. |
  | `GET /shops?box=lng,lat,-90.2,13.1,-87.6,14.5` | The documents inside the box west, south, east, north, edges included. West above east crosses the date line. Works with `near`, `limit`, `skip`, `?field=value` and `where`. Both read the whole collection for now. |
  | `POST /_index` with `{"collection":"customers","field":"team"}` | From then on `?team=red` and `?order=team` read the index and not the whole collection. |
  | `POST /_batch` with `[{"method":"POST","path":"/customers","body":{...}}, ...]` | Several writes: all of them happen, or none. |
  | `POST /_backup` with `{"name":"monday"}` | A copy of the whole store in the folder `<store>.backup-monday`, which must be new. To go back to it, stop the program and use that folder as the store. |

  "" is "not found" (status 404 through `Http.Ask`). The folder is `$SANGRE_STORE`, or `store` where the program
  runs; it stays open while the program runs, and only one program can have it open. Documents stay on disk: one is
  read in about 40 microseconds, and an add takes about 5 ms because it is safely on disk when the answer comes
  (1,000 adds in one `_batch` take 0.4 s). A collection's name is letters, digits, `-` and `_`. Without an index a
  filter or an order walks the collection (about 6 ms for 20,000 documents); `?where=` always does. `?after=` is
  for lists with no order; with `?order=` use `?skip=`. Under .NET the same class keeps one file for each
  document, so an index changes nothing there and the two do not share a folder.
- A server: `Http.Serve(8080, Store.Answer, token);` answers other programs on this machine at
  `http://127.0.0.1:8080/data/customers` with the same requests; `Http.ServeAll` answers other machines too and
  needs the token. The second argument is any method `(method, url, body) => answer` of yours; "" is status 404.
  With a token a request must carry the header `"Authorization", "Bearer " + token`, or it gets 401. It does not
  return, and it is for a console program. Requests are answered one at a time, which is what keeps many clients
  safe. The traffic is not encrypted: over the internet put it behind a private network or a proxy with HTTPS.
  One token is the whole sign-in: there are no users or rights yet. A client escapes what it puts in an address:
  `$"{server}/data/customers?where={Http.Escape("team = 'red'")}"`. See `sample/server` and `sample/web`.
- Files through a server: list `"Sangre-Body-Base64"` among the headers of `Http.Serve` and a PUT or POST carries
  its body's bytes there, as base64, whatever they are: `Files.FromBase64(path, Json.Text(headers, "Sangre-Body-Base64"))`
  keeps them. `Http.ReplyFile(200, path, new[] { "Content-Type", "image/png" })` answers with a file's bytes (404
  when it cannot be read); `Http.ReplyBytes(200, base64, headers)` does the same for bytes held as base64. A body that is not text arrives as `""` in `body`. Up to 32 MB, all of it in memory.
  See `sample/bytes`.
- Pictures made smaller: `Pictures.Fit("in.jpg", "out.webp", 320, 320, "webp")` reads a PNG, JPEG, GIF, WebP or BMP
  and writes it as `png`, `jpeg` or `webp`, fitted inside that size, keeping its shape, never made larger. It gives
  `"WxH"`, or `""` when it cannot be done. Native only: on .NET it gives `""`. See `sample/shrink`.
- Files to and from another server: `Http.Upload("PUT", url, headers, "photo.png")` sends a file as the body and
  gives the status and the answer; `Http.Download(url, headers, "photo.png")` writes the answer to a file when the
  status is 2xx (up to 1 GB, whole in memory on its way), and gives the answer as text otherwise. `Secret.Hmac(keyHex, text)` is HMAC-SHA256, which S3 and
  Azure sign requests with; `Secret.Hex`, `Secret.HexToBase64` and `Secret.Base64ToHex` carry keys between forms.
  See `sample/carry`.
- HTTPS: start the program with `SANGRE_TLS_CERT` and `SANGRE_TLS_KEY` naming two PEM files, the certificate
  (followed by its chain) and its private key, and every `Http.Serve…` speaks HTTPS on its port and nothing
  else. The key is RSA or P-256, not encrypted; a file that cannot be used is named in one line and nothing is
  served. The native program only: on .NET the program says so and serves nothing. Blood's TLS is not audited.
- Several requests at once, safely: `Http.ServeTogether(port, Answer, headers)` (and `ServeTogetherAll`), for a
  method of five parameters. GET requests are answered together, on up to eight threads; any other request is
  answered alone, so a method may read a document and write it back. A GET must not make a change that a second
  GET at the same moment could make differently: a GET that finds it has to write returns `Http.Alone()` before
  writing anything, is run again alone, and then finds `"Sangre-Alone":"true"` among its headers. See `sample/together`.
- Several requests at once: `Http.ServeMany` and `Http.ServeManyAll` take the same arguments and answer on up to
  eight threads. The method then runs more than once at the same moment: the store itself stays whole, but two
  requests that read a document and write it back can undo each other. Use it for a method that mostly asks
  other servers, like the balancer in `sample/sync`, or that only reads. A program may have several `Http.Serve`
  lines when they all name the same method. See [sample/many](../sample/many), a server that asks itself.
- People who sign in: give `Http.Serve(port, Answer)` a method of four parameters,
  `(method, url, token, body) => answer`, and it gets the token each request carried ("" for none) and decides
  itself who may do what; no shared token is asked for. `Secret.Hash(password)` is what to keep in place of a
  password (PBKDF2 with SHA-256, 600,000 rounds, a new salt each time), `Secret.Check(password, kept)` tests one,
  `Secret.Token()` is 64 letters nobody can guess, and `Secret.Digest(text)` is its SHA-256: keep the digest of a
  token, hand the token to the person. `Clock.Seconds()` is the time, in seconds since 1970.
- A signature anyone can check (ES256, the kind a JSON Web Token carries): `Secret.SigningKey()` makes a private key
  (64 hex letters), `Secret.PublicKey(key)` is its public half as `x.y` (the two values of a JWK),
  `Secret.Sign(key, text)` signs and `Secret.Signed(publicKey, text, signature)` checks. `Secret.Encode(text)` and
  `Secret.Decode(text)` are base64url, the form of each part of a token. `Http.Unescape(text)` reads one value of a
  form body back (`+` and `%XX`). See `sample/signed`, and `sample/singular/SignIn.cs` for sign-in built on them.
- A file inside JSON: `Files.ToBase64(file)` is the file as text ("" when it cannot be read) and
  `Files.FromBase64(file, text)` writes it back (false when it cannot). That is how a picture travels.
- All of it together: `sample/plaza-server` and `sample/plaza` are a small social network, with accounts, posts,
  pictures, likes and follows. See [PLAZA.md](PLAZA.md).
- Objects that save themselves: `class Customer : Persistent { public string Name = ""; public int Seats; }` and
  `var session = new Session("app://data");` (the store above, or a server's address). `session.Save(customer)` adds
  it and sets `customer.Id`, or replaces what was saved under that Id; `session.Find<Customer>(7)` gives it back, or
  null; `session.Query<Customer>("Seats >= 10 and Active = true")` gives a list, `""` for all of them;
  `session.Delete(customer)`. The collection is the class's name in small letters and the fields keep their names,
  so a criteria is written with them. Fields can be text, `int`, `long`, `double` and `bool`; another object is
  kept by its Id (`public long Customer;`). .NET finds the fields while the program runs; Blood cannot, so Sangre
  writes the session out for your classes as it builds. Not there yet: a field that is an object or a list, an
  order for `Query`, several saves as one. A `Find` result goes into a name before it is saved or deleted
  (`var c = session.Find<Customer>(1)!; session.Delete(c);`), and a `Session` is not used inside a `Persistent`
  class. See [sample/objects](../sample/objects).
- Several nodes: [sample/sync](../sample/sync) has `Deltas.cs`, a file to copy into a project. `Deltas.Answer` is
  used where `Store.Answer` would be, and beside every change it writes one line (a delta: which node, what
  change) into the collection `deltas`, in the same batch. `Deltas.Sync(local, hub, token)` sends this node's lines
  to a hub and takes the others' from it; the hub is the same program serving `Deltas.Answer`. A new document's
  number ends in the node's own two digits (`SANGRE_NODE`, 1 to 99), so two nodes never give the same one. The
  model is SyncFramework's. Not there: two nodes changing the same document between two syncs (the one the hub
  hears last wins there, and the nodes can end up different), and writes sent through `_batch` are not logged.
- Through a SyncFramework server: `SyncFramework.cs` in the same sample. `SyncFramework.Exchange(local, server, node)`
  pushes and fetches like the library's `SyncFrameworkHttpClient`, so a node shares a server made with
  `BIT.Data.Sync.AspNetCore` with .NET apps. A delta's `Operation` holds the change as Deltas writes it; a node
  that keeps SQL there cannot apply it. See `sample/sync/syncframework.sh`.
- One address for several nodes: `Node.cs` in the same sample is hub, node and balancer in one program. A node
  that serves calls `Deltas.Sync` before a read and after a change; the balancer (`Balance`, 30 lines) sends each
  request to the next node with `Http.Ask` and passes over a node whose status is 0. `sample/sync/balance.sh`
  runs three nodes and stops one. The balancer uses `Http.ServeMany`; hub and nodes answer one request at a time.
- Headers and a status of your own: a method of five parameters, `(method, url, token, headers, body) => answer`,
  also gets the headers the program asked for, as JSON: `Http.Serve(8080, Answer, new[] { "If-Match", "X-App-Id" })`
  gives `{"If-Match":"3","X-App-Id":"shop"}`, read with `Json.Text(headers, "If-Match")`; a header the request did
  not carry is left out (`Json.Has`). The list is written in place, as the third argument. To answer with another
  status, `return Http.Reply(409, "{\"error\":\"Conflict\"}");` (204 with `""` for nothing to say), and with
  headers, written like those of `Http.Ask`, `Http.ReplyWith(200, body, new[] { "ETag", "4" })`. A header's value
  cannot be empty. See [sample/reply](../sample/reply), one document replaced only by who read its last revision.
- PostgreSQL: `Sql.Query("postgres://user:password@host:5432/database", "select id, name from people where team = $1", new[] { "red" })`
  gives the rows as JSON, `[{"id":7,"name":"Ana"}]`, read with `Json`. `$1`, `$2`... take the values, which are
  texts: write `$1::int` where a number is meant. A value is never part of the statement. Whole numbers, floats
  and numerics, `true` and `false`, `json` and `jsonb` go into the rows as they are, nothing is `null`, and
  anything else, a date too, is a text. A statement that returns nothing gives `[]`, and one that failed gives "";
  `Sql.Ask` gives the error too: `var (error, rows) = Sql.Ask(...)`, with the server's code first (`23505: ...`).
  Every statement opens its own connection (about 2 ms on the same machine), so there are no transactions across
  statements yet: put what must happen together in one statement. Under .NET the project needs the `Npgsql`
  package. See `sample/sql`.
- Criteria, a filter written as text: `Json.Matches(document, "team = 'red' and (seats >= 10 or not active = true)")`.
  Comparisons `=`, `!=`, `<`, `<=`, `>`, `>=`; `contains`, `startswith`, `endswith`; `and`, `or`, `not` and
  brackets; values are `'text'` (`''` is one quote), a number, `true`, `false`, `null`; a field is a path, in `[ ]`
  if you like: `[address.city]`. A field that is not there equals nothing. The same text works in the store's
  `?where=`.
- JSON by path: `Json.Text(json, "lines.0.item")`, `Json.Number`, `Json.Has`, `Json.Count` (items of a list or fields
  of an object), `Json.Keys`, `Json.Raw` (that part, still JSON) and `Json.Quote(text)` to write a string into JSON.
  `Json.Bytes(text)` gives a text as the list of its UTF-8 bytes (`"hi"` is `[104,105]`) and `Json.FromBytes(list)`
  reads one back: some servers carry bytes that way.
  A step of digits is a place in a list; in an object it is a name like any other (`"42"`). A name with a dot in
  it cannot be reached by a path.
  What is not there is `""`, `0` or empty: nothing throws. `System.Text.Json` and its attributes are not supported.
  To run the same file on .NET, add `sangre/Sangre.UI.cs` to the project, as [sample/web](../sample/web) does;
  [Fetch.cs](../sample/Fetch.cs) is a window that loads a list.
- `{{` and `}}` in a `$"..."` string print one brace.

Anything else stops the build with the file and the line.

## Where it is not like .NET

- `.Length` of a string counts UTF-8 bytes. .NET counts UTF-16 units. For plain English text it is the same number.
- `new string[n]` is filled with `""`, not `null`.
- Shared objects. A Blood value has one owner, a C# object can be reached from many places. When your program
  does that with a class (one object in two lists, in a list and a field, under two names, a `Node` with a
  `Next`, a tree whose nodes know their parent, objects as `Dictionary` values that you change in place), Sangre
  keeps the objects of that class in a heap of its own, one list per class, and the C# reference becomes the
  place in that list. You write nothing for it: Sangre sees the second reference and builds that class this way.
  `==` between two such objects asks if they are the same object, as in C#. See [Shared.cs](../sample/Shared.cs).
  Classes that never get a second reference stay plain values, which is faster.
- Shared objects also work with base classes, interfaces and virtual methods, in window programs (the state can be
  a class and hold them, see [Team.cs](../sample/Team.cs)) and in libraries (each public function starts with a
  heap of its own, gone when it returns).
- Shared objects are freed. At the end of each loop round, in any method, and after each message of a window, the
  objects no variable reaches any more are blanked and their places used again; it runs when as many objects were
  made as were alive the last time. Inside a method only what was made since the method began can go (its callers
  may hold the rest); a full pass runs in the loops of `Main` and after each message.
  [Free.cs](../sample/Free.cs) and [FreeInside.cs](../sample/FreeInside.cs) make millions of objects in two megabytes.
  Dictionaries with objects as keys or values are followed too.
- A list or a dictionary itself still has one owner (`box.Items = items;` then `items.Add(1);` is refused with the
  line): only objects are shared.
- A drawing method of a window may make shared objects of its own. It works on a copy of the objects, so what it
  would change in the state is gone after the frame, where .NET would keep it: change the state in the update
  method. `s.X = ...` on the state inside a drawing method is refused; a change hidden in a method it calls is not seen.
  A field of such a class declared without `?` and never set reads as a blank object, where C# would throw.
- A field declared without `?` is never null: an object field you did not set holds an empty object, a list field an empty list.
- No inheritance, no interfaces, no `static` fields, no `ToString()`.
- A file that cannot be read or written ends the program with the system's message. .NET throws an exception.
- A missing key in `d[key]`, a key added twice with `Add`, and `int.Parse` of text that is not a number stop the program.
- A value read from a `Dictionary` is a copy. Changing it in place (`d[key].Count = 1`, `d[key].Add(x)`) is refused;
  assign the whole value again.
- A `Dictionary` lists its keys in the order they were added.
- A bad index in `list.Insert` or `list.RemoveAt` stops the program. .NET throws an exception.
- `b = a` for two lists moves the list, the same as for arrays below.
- `b = a` for two arrays moves the array. In C# both names would share it. If you use `a` afterwards, Blood refuses the
  program.
- Very large and very small `double` values print as `1e20`. .NET prints `1E+20`.
- A division by zero stops the program. Through the library bindings it arrives as an `InvalidOperationException`.

## Teach it something new

Most missing pieces are small. For a .NET call that Sangre does not know:

1. Add a line to the `Bridge` table in [Program.cs](../sangre/Program.cs): the .NET name on the left, the Blood call on the right.
2. If Blood has no such function, write it in [runtime.blood](../sangre/runtime.blood).
3. Use it in [Hello.cs](../sample/Hello.cs) and run `./test.sh`. The test compares the native output with .NET.
