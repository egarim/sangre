# Sangre roadmap

Two rules for every step.

**It is not a word-for-word translation.** Blood is the compile target, C# is the language. Where both have an idea,
Sangre translates it. Where C# has an idea and Blood does not, Sangre builds it once, the C# way, in the
[runtime](../sangre/runtime.blood), and a table in the translator points to it (the bridge). Where Blood has something
that C# does not, such as its windows, Sangre gives it a C# face. Your C# is not bent to fit Blood.

**Done means the same result.** A C# feature is done when a sample that uses it gives the same result natively as on
.NET, checked by `./test.sh`.

First correct, then fast: a bridge piece may start simple, for example reference counting for objects, and the generator
can later replace it with something cheaper where it can prove that this is safe.

## Done

| Step | What |
|---|---|
| 0 | Numbers, `bool`, control flow, static methods. Native library called from C#, 10,260 results compared with .NET. |
| 1 | Strings, arrays, `Console` output. Native executables; output compared with .NET line by line. |
| 2 | Enums, plain structs, `switch`, `ref`. Native window apps through Blood's `ui` library. |
| 4a | `List<T>`: `Add`, `Insert`, `RemoveAt`, `Remove`, `Contains`, `IndexOf`, `Sort`, `Reverse`, `Clear`, `Count`, indexing, `foreach`. Output compared with .NET. |
| 9 | Classes with one owner: fields, properties, a constructor, methods, objects inside objects and in lists. Sangre refuses a second reference instead of guessing. Output compared with .NET. |
| 4b, 6a | `Dictionary<K,V>`, reading and writing files, `Split`, `Substring`, `int.Parse`, `ToString()`. Output compared with .NET. |
| 3a | Several `.cs` files per build: `sangre build <folder>`. |
| 9a | Window controls: text field, tabs, list rows, scrolling, side panel, code text. Messages that carry a number or text. State as a class; file access from the update method. |
| 9b | Sangre Studio, first version ([Studio.cs](../sample/Studio.cs)): file list, C# beside the generated Blood, Build, output. Read-only. |
| 9c | Editing in Sangre Studio: an `Editor` control, Save, and Build that saves first. |
| 9e | A second name for an object (`var doc = s.Docs[i]`), with the unsafe cases refused. Output compared with .NET ([Names.cs](../sample/Names.cs)). |
| 9o | Shared objects: a class whose objects get a second reference lives in a heap, found by Sangre itself. One object in two lists, linked lists, trees with parents. Output compared with .NET ([Shared.cs](../sample/Shared.cs)). Syntax colour in the Studio editor. |
| 9p | Shared objects with base classes and interfaces, in window programs ([Team.cs](../sample/Team.cs)) and libraries; shared objects are freed by mark and sweep at safe points ([Free.cs](../sample/Free.cs)). Generic methods. In the Studio: the keyboard follows a jump to an error, comments and strings over several lines are coloured. |
| 9q | Freeing inside the loops of any method (objects older than the method are kept), full passes that inner ones cannot starve, dictionaries with objects as keys; drawing methods may make shared objects; generic methods in generic and derived classes; string order as in .NET for ASCII ([Order.cs](../sample/Order.cs)). |
| 9r | Lambdas and methods as values, with captured variables shared as in C# ([Lambdas.cs](../sample/Lambdas.cs)); tuples, `HashSet`, initializers after constructors, virtual generic methods ([Gaps.cs](../sample/Gaps.cs)); generic classes with base classes and interfaces ([GenericFamilies.cs](../sample/GenericFamilies.cs)). Output compared with .NET. |
| 9n | Generic classes (one Blood struct per use) and more of Dictionary. Output compared with .NET ([Generics.cs](../sample/Generics.cs)). `sangre app`, the Studio as an installed app, startup project. |
| 9m | Debugger: `sangre debug --break File.cs:line` stops at C# lines through lldb and shows the variables; in the Studio as Debug > Run to the Marked Line. |
| 9l | xUnit `[Fact]` and `Assert` run under `sangre test`; [sample/checks](../sample/checks) also runs under `dotnet test`. Version 0.2.0. |
| 9k | Switch expressions and patterns, StringBuilder, lambdas in variables. Output compared with .NET ([More.cs](../sample/More.cs)). |
| 9j | LINQ: Where, Select, Any, All, Count, First, Sum, Max, Min, OrderBy, Take, Skip, Distinct, ToList. Output compared with .NET ([Queries.cs](../sample/Queries.cs)). |
| 9i | Inheritance and interfaces: base classes, abstract and virtual methods, overrides, base calls, interfaces, `is`. Output compared with .NET ([Shapes.cs](../sample/Shapes.cs)). |
| 9h | `null`: nullable strings, numbers and objects as Blood's `Option`, with `??`, `?.`, `??=` and the null tests. Output compared with .NET ([Nulls.cs](../sample/Nulls.cs)). |
| 9g | Exceptions: throw, try/catch/finally, typed catches, own exception classes, the .NET message and exit code when uncaught. Output compared with .NET ([Exceptions.cs](../sample/Exceptions.cs)). |
| 9f | A test framework: `[Test]`, `Assert`, `sangre test`; Run All Tests in Sangre Studio. |
| 9d | Sangre Studio in the layout of Visual Studio: menu bar, toolbar, Solution Explorer tree, Properties, document tabs, line numbers, Error List, Output, New Project, Start. Controls for menus, popups, shortcuts, tables and docked panels; text, path, folder and environment calls in the bridge. |
| 2b | The bridge: a table of .NET calls and a Blood runtime. First entries: five `string` methods, `Math.Abs`, `Min`, `Max`. |

## Next

| Step | What | Why it's next | Difficulty |
|---|---|---|---|
| 3 | `char`, `do/while`, `++` inside expressions, the rest of `Math`, `int.Parse`, `ToString()` | The gaps you hit first when writing a real small program. Mostly new lines in the bridge table. | Low |
| 4 | `StringBuilder`, more `string` methods (`IndexOf`, `ToUpper`, `Join`), `TryGetValue` | Blood has direct equivalents (`Vec`, `Map`, `str`) | Low to medium |
| 5 | More UI: text fields, lists, lists of rows built in a loop, styles, messages that carry a value | Needed for any window beyond buttons and switches | Medium |
| 6 | Folders, arguments, environment, time | Maps onto Blood's services (`std.sys.Fs`, `Clock`); Sangre already tracks which methods need which service | Medium |
| 7 | Exceptions: `throw`, `try/catch` | Maps onto Blood's `fails` / `catch` | Medium |
| 8 | Strings and arrays across the library boundary | Lets a .NET app hand real data to a Sangre library | Medium |
| 11 | Interfaces, generics, lambdas and LINQ | Blood has traits, generics and closures, but the rules differ | High |

## Not planned

- Reflection, `dynamic`, runtime code generation, and the .NET library as a whole. Sangre maps chosen .NET APIs
  onto Blood's libraries one by one; it will never be a second .NET runtime.
- Existing NuGet packages. They are compiled .NET code, not C# source Sangre can translate.

## Risks

- **Blood moves fast.** It is pre-alpha with no compatibility promise and releases almost daily. Sangre pins
  nothing yet; `./test.sh` is how a Blood update gets checked.
- **Step 10 decides the ceiling.** Up to step 9 Sangre is a way to write small native tools and windows in C#.
  Whether it can take ordinary object-heavy C# depends on how well shared objects map onto Blood's ownership.
- **Speed is not the selling point so far.** On the one benchmark run, .NET and the Blood build were equal.
  The gains are startup, binary size (a 236 KB console program, a 1.4 MB window app) and no runtime to install.
