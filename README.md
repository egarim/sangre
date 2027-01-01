<p align="center"><img src="docs/media/landing.svg" alt="Write C#. Ship Blood. On the left a C# file, Counter.cs. On the right a terminal: sangre build Counter.cs makes a native window app of 1.4 megabytes, with no runtime to install and no new language to learn."></p>

<h1 align="center">Sangre</h1>
<p align="center"><b>Write C#. Ship Blood. The language you already know, a native program with no runtime to install.</b></p>
<p align="center"><a href="#try-it">Try it</a> · <a href="#what-you-get">What you get</a> · <a href="#translate-bridge-face">Translate, bridge, face</a> · <a href="#a-window-in-c">A window in C#</a> · <a href="#what-it-cannot-do-yet">What it cannot do yet</a> · <a href="docs/GUIDE.md">Guide</a> · <a href="docs/CONTROLS.md">Controls</a> · <a href="docs/ROADMAP.md">Roadmap</a></p>

**The problem.** A new language arrives. It is fast, its programs are small, and they need no runtime. Everybody is
talking about it. To use it, you have to learn it: new words, new rules, new habits. And [Blood](https://github.com/anomalyco/blood),
the one everybody is talking about, came out on December 22, 2026 and changes almost every day.

You already know a language. It is well defined, it has great tools, and you have used it for years.

**The product.** Sangre lets you keep C#. You write a normal `.cs` file. Sangre translates it to Blood, and Blood makes
the native program. C# is the language. Blood is the compile target.

| You write | You get |
| --- | --- |
| `Hello.cs`, a console program | `hello`, 236 KB. It needs nothing but the system. |
| `Counter.cs`, a window with buttons | `counter`, a native window app of 1.4 MB |
| `Logic.cs`, a class of functions | `liblogic.dylib`, 119 KB, and the C# code to call it from .NET |

**You do not learn Blood. Your C# does.**

## The same file, two ways

How do we know that the native program does what the C# says? We run the same file twice. Once on .NET, once through
Blood. Then we compare.

| Sample | What is compared | Result |
| --- | --- | --- |
| [Logic.cs](sample/Logic.cs) | 10,260 results: primes, overflow that wraps, casts that cut, square roots | all the same |
| [Hello.cs](sample/Hello.cs) | Every line the program prints: text, arrays, numbers | all the same |
| [Classes.cs](sample/Classes.cs) | Every line the program prints, using classes with fields, properties and methods | all the same |
| [Words.cs](sample/Words.cs) | Every line the program prints, using `Dictionary` and files | all the same |
| [shop/](sample/shop) | Every line the program prints; three `.cs` files built as one program | all the same |
| [Lists.cs](sample/Lists.cs) | Every line the program prints, using `List<T>` | all the same |

One command does it again on your computer: `./test.sh`.

## What you get

| What the file has | What Sangre builds | For whom |
| --- | --- | --- |
| `static void Main()` | A native program for the terminal | Small tools that start at once |
| A `Main` that calls `App.Run` | A native window app | Small desktop apps |
| No `Main` | A native library, with C# bindings | .NET apps that want one fast, small part |

It is an experiment, started on December 27, 2026, on top of a language that is pre-alpha. The code is open source (MIT).

## Translate, bridge, face

Sangre is not a word-for-word translation. Some ideas exist in both languages, some only in one. So there are three
ways, and every C# feature goes one of them.

| Way | When | Example |
| --- | --- | --- |
| **Translate** | Both languages have the idea | A `for` loop, an `int`, an `if`. C# says `long`, Blood says `i64`. |
| **Bridge** | C# has it, Blood has no word for it | `Math.Abs`, or the way C# prints `100.0` as `100` and `true` as `True`. We build it once, the C# way, in a small [Blood runtime](sangre/runtime.blood). |
| **Face** | Blood has it, C# has no word for it | Blood's native windows. We give them a [C# face](sangre/Sangre.UI.cs): `v.Button("+", Msg.Up)`. |

When a piece is missing, we do not bend your C#. We build the missing piece.

And where none of the three works yet, Sangre stops and tells you the file and the line. It never guesses.

```text
Orders.cs(5): sangre does not support 'TryStatement' yet
```

## How the parts fit

```mermaid
flowchart LR
    A["Your .cs file"] --> B["Roslyn<br/>checks that it is real C#"]
    B --> C["Sangre<br/>translate, bridge, face"]
    C --> D["Blood source<br/>+ the Sangre runtime"]
    D --> E["Blood compiler"]
    E --> F["Native program,<br/>window app or library"]
```

| Part | What we use it for |
| --- | --- |
| [Roslyn](https://github.com/dotnet/roslyn) | The real C# compiler. It reads your file and knows every type, so Sangre never has to guess what the C# means. |
| Sangre | One C# file of about 630 lines. It writes the Blood source. |
| The bridge table | A list in Sangre: this .NET call becomes that Blood call |
| The Sangre runtime | The C# ideas that Blood does not have, written once in Blood |
| [Blood](https://github.com/anomalyco/blood) | Checks the result and makes the native program |

**Is it a new language?** No. There is no new syntax and nothing to learn. If a file builds with Sangre, it is also a
normal C# file that .NET can run.

## A window in C#

<p align="center"><img src="docs/media/counter.gif" width="420" alt="The Sangre counter window: a real capture of sample/Counter.cs running as a native macOS program"></p>

This is a real capture of [sample/Counter.cs](sample/Counter.cs) after `sangre build`, with the buttons pressed one by one.

Blood can draw native windows. Sangre gives that a C# face. A window app has four parts: what the window shows, what the
user can do, how to draw it, and what changes.

```csharp
using Sangre;

struct State { public int Count; }
enum Msg { Up, Reset }

static class Tiny
{
    static void Draw(State s, View v)
    {
        v.Label($"Count: {s.Count}");
        v.Row(r => { r.Button("+", Msg.Up); r.Button("Reset", Msg.Reset); });
    }

    static void On(ref State s, Msg msg)
    {
        switch (msg)
        {
            case Msg.Up: s.Count++; break;
            case Msg.Reset: s.Count = 0; break;
        }
    }

    static void Main() => App.Run<State, Msg>("Tiny", 320, 160, new State(), Draw, On);
}
```

That is the whole app. No project file, no XAML, no designer. A bigger one: [Counter.cs](sample/Counter.cs).

A window can also have a text field, tabs, a list, scrolling text and side panels, and its code can read files.
<p align="center"><img src="docs/media/studio.jpg" width="820" alt="Sangre Studio in the layout of Visual Studio: a menu bar, a toolbar with Build and Start, Hello.cs open in a tab with line numbers, the Output pane showing a build and the program's output, and the Solution Explorer and Properties docked at the right"></p>

That is [Studio.cs](sample/Studio.cs): Sangre Studio, a small IDE in the layout of Visual Studio. Solution Explorer and
Properties at the right, files in tabs, Error List and Output below, a menu bar with the usual keys. File > New Project
makes a console app, a window app or a class library; Start builds it and runs it. Test > Run All Tests runs the
`[Test]` methods, a click in the Error List jumps to the line, and Edit has Find, Replace All and Find in Files.
The Test Explorer lists each test in green or red, the Solution Explorer adds and deletes files, and typing over
(Name) in Properties renames the file. Debug > Set as Startup Project makes Start build that project whatever
file is in front. `./install-studio.sh` installs the `sangre` tool and puts Sangre Studio.app in ~/Applications; it
opens ~/SangreProjects. Every project it makes has a
`.csproj`, so Visual Studio and `dotnet build` open it as well. It is written in C# and built by
Sangre itself. A smaller one, [Browser.cs](sample/Browser.cs):

<p align="center"><img src="docs/media/browser.jpg" width="640" alt="The Sangre browser sample: a file list with a filter field on the left, tabs and the source of Words.cs in a fixed-width font on the right"></p>

## Try it

An agent (Claude Code, Codex and the like) can do all of this for you: point it at [AGENTS.md](AGENTS.md), which has
the install steps, the checks and the rules for writing C# that Sangre takes.

You need a Mac with Apple silicon, the .NET 10 SDK, the Xcode Command Line Tools and
[Blood](https://github.com/anomalyco/blood#get-started). Then:

```bash
git clone https://github.com/egarim/sangre && cd sangre
./test.sh                                # builds the three samples and compares them with .NET
./sangre.sh build sample/Counter.cs      # your own file works the same way
./out/counter/counter
```

Then change `sample/Hello.cs`, or write your own file. The [guide](docs/GUIDE.md) lists the C# that works today.

## The .NET way: a tool and templates

Sangre is a `dotnet tool`, so the command is the same on every system, and it comes with `dotnet new` templates.
They are not on NuGet yet; until then, pack them from this repo:

```bash
dotnet pack sangre -c Release -o pkg && dotnet pack templates -o pkg
dotnet tool install -g Sangre --add-source pkg
dotnet new install pkg/Sangre.Templates.0.3.0.nupkg
```

```bash
sangre doctor                        # is everything installed? .NET, Blood, the C compiler
dotnet new sangre-window -n MyApp    # or sangre-console, sangre-library
cd MyApp && dotnet build             # also makes the native program, in out/
sangre check MyApp.cs                # is this file inside what Sangre supports? Builds nothing
sangre test MyApp                    # build and run its [Test] (or xUnit [Fact]) methods
sangre debug MyApp --break MyApp.cs:12   # run it; show the variables each time that line is reached
sangre app MyApp --name "My App"      # a window program as a macOS .app
```

`sangre new window MyApp` writes the same files as the template, from the same source in [templates/](templates).
`check` stops at the first thing it cannot translate and names the file and line.

## What it cannot do yet

- **It is an experiment,** and Blood itself is pre-alpha. Blood changes almost every day, and a new version can break Sangre.
- **Classes.** Fields, properties, one constructor, methods, generic classes and methods (also with base classes and interfaces), tuples, lambdas kept as values, shared objects (freed when nothing reaches them), objects inside objects and in lists work.
  `null` works for anything declared with `?`, and so do base classes, virtual methods and interfaces.
  One object in two lists or fields works too (linked lists, trees, object graphs): Sangre keeps such a class in a heap of its own.
  Not there: events (`+=` on delegates), more than one constructor, method overloads, virtual properties.
- Exceptions work (`throw`, `try`, `catch`, `finally`), with the type name and the message. An index out of range or a division by zero still stops the program without one.
- The debugger is small: `sangre debug Hello.cs --break Hello.cs:24` stops at that C# line every time and prints the
  variables (Debug > Run to the Marked Line in the Studio). No stepping, and a string shows as an address, not its text.
- A window app runs only as a native build. On .NET the window calls do nothing.
- HTTPS, and TLS to PostgreSQL, run on Blood's own TLS and crypto, written in Blood: nothing to download, and the
  same as before Blood 0.0.30 made programs name theirs. Blood marks them unaudited; its audited choice is the
  AWS-LC library, which Sangre does not use yet.
- A window also builds for a terminal (`sangre build sample/Greet.cs --target terminal`, see the
  [guide](docs/GUIDE.md#a-window-in-a-terminal)): the same `Draw` and `On`, drawn in letters, for a machine
  you reach over SSH. The common controls are there; the rest stop the build by name.
- A window also builds for a browser (`sangre build sample/Counter.cs --target web`, see the
  [guide](docs/GUIDE.md#a-window-in-a-browser)), where it can ask a server (`Http`) and read a setting; no files,
  no store and no pictures there yet.
- Tried on macOS with Apple silicon only. Blood also runs on Linux; Sangre has not been tried there.
- **It is not faster than .NET so far.** In the one test we ran, counting primes up to 3 million, both took about 0.3
  seconds. What you gain is size, start-up and nothing to install.
- Nobody has looked at the window app with a screen reader.

## For developers

| | |
| --- | --- |
| `sangre/Program.cs` | The whole translator |
| `sangre/runtime.blood` | The bridge: C# ideas written in Blood |
| `sangre/Sangre.UI.cs` | The face: Blood's windows, as C# |
| `sample/` | A library, a console program and a window app |
| `host/` | Calls the native library from .NET and compares 10,260 results |
| `docs/` | The [guide](docs/GUIDE.md), the [controls](docs/CONTROLS.md), the [roadmap](docs/ROADMAP.md) and the [posts](docs/press/README.md) |

```bash
./test.sh        # every sample, native against .NET
```

To teach Sangre a new .NET call, add one line to the bridge table in `Program.cs` and, if Blood has no such function,
write it in `runtime.blood`. To check it, use it in a sample: the test compares it with .NET.

This was run by the author, and by nobody else so far.

## Credits and licence

Made by Joche Ojeda. Sangre is built on Blood, made by Anomaly (anomalyco): it makes Blood programs from C#, so you do
not have to learn a new language. "Sangre" is the Spanish word for blood.

Copyright (c) 2026 Jose Ojeda. [MIT](LICENSE): use it anywhere.
