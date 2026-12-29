# Posts

Nothing has been posted yet. Every number below comes from `./test.sh` on one Mac with Apple silicon, on December 27,
2026, with Blood 0.0.25. Run it again before posting and change the numbers if they moved.

## Order

| Day | What | Where | Words |
| --- | --- | --- | --- |
| 1 | Launch | X, Bluesky, Mastodon, LinkedIn | Write C#. Ship Blood. |
| 2 | The window | all | A native window app in 24 lines of C#. No project file. |
| 3 | The proof | all, r/csharp | We ran the same file twice. 10,260 results. All the same. |
| 4 | The bridge | all, r/dotnet | Blood has no `Math.Abs`. So we built it. |
| 5 | The honest one | all, r/dotnet | It is not faster than .NET. Here is what it is. |
| 6 | The error | all | It does not guess. It tells you the line. |
| 7 | The article | LinkedIn, dev.to, blog | You do not learn Blood. Your C# does. |

**When you write your own text:** say "experiment". Say that Blood is made by Anomaly and is pre-alpha, and that Sangre makes
Blood programs from C#, so you do not have to learn a new language. Do not write "not made or endorsed by". Never say that Sangre is faster than .NET: in our one test it was not. Never say
"any C#": say "a small part of C#, with a list". Do not say that Blood or .NET is bad. Both are good, which is the point.

## Launch post, X / Bluesky / Mastodon

> There is a new language everybody is talking about. Blood.
> I did not want to learn a new language.
>
> So my C# learned it instead.
>
> Sangre: write C#, get a native program. 236 KB. Nothing to install.
>
> #csharp #dotnet #bloodlang

## The window, X / Bluesky / Mastodon

> A struct for what the window shows.
> An enum for what the user can do.
> One method to draw. One method to change.
>
> 24 lines of C#. One command. A native window app of 1.4 MB.
> No project file. No XAML. No runtime.
>
> #csharp #dotnet

## The proof, X / Bluesky / Mastodon

> How do you trust a translator?
>
> Run the same C# file twice. Once on .NET. Once through Blood.
> Compare everything.
>
> 10,260 results. Overflow that wraps. Casts that cut. Square roots.
> All the same.
>
> One command does it again on your computer.

## The bridge, X / Bluesky / Mastodon

> Blood has no `Math.Abs`. C# prints 100.0 as "100", Blood prints "100.0".
>
> We could have said "not supported".
> We built the missing piece instead: a table and a small runtime, written once.
>
> When a piece is missing, we do not bend your C#. We build the piece.

## The honest one, X / Bluesky / Mastodon

> Is it faster than .NET?
>
> No. Counting primes up to 3 million: 0.3 seconds both ways.
>
> What you get is a 236 KB program that starts at once and needs nothing installed.
> What you do not get yet: classes. That is the hard part, and it is on the roadmap.

## The error, X / Bluesky / Mastodon

> Orders.cs(5): sangre does not support 'TryStatement' yet
>
> That is what happens when you write C# that Sangre does not know.
> It stops. It gives you the file and the line.
> It never guesses what you meant.

## Launch post, LinkedIn

> Every few years a new language arrives, and it is better at something. This month it is Blood: small native programs,
> no garbage collector, no runtime.
>
> And every time, the price is the same. You have to learn it. New words, new rules, new habits, and a language that
> is still changing every day.
>
> I tried something else. I kept C#, and made Blood the compile target. You write a normal C# file. A small tool
> translates it, and Blood makes the native program: a console tool of 236 KB, a window app of 1.4 MB, or a library that a
> .NET app can call.
>
> It is not a word-for-word translation. Where Blood has no word for a C# idea, we build that idea once. Where Blood has
> something C# does not, such as its windows, we give it a C# face.
>
> To check it, the same file runs twice, on .NET and through Blood, and 10,260 results are compared. They are all the same.
>
> It is an experiment, and it is honest about its limits: a small part of C#, no classes yet, and it is not faster than
> .NET. The code is open source (MIT). Blood is made by Anomaly; this project is not part of it.
>
> Write C#. Ship Blood.

## r/csharp

> **I made Blood a compile target for C#: same file, run on .NET and natively, 10,260 results compared**
>
> Roslyn does the parsing and the types, about 630 lines of C# write Blood source, Blood makes the binary. Write-up of
> what maps one to one, what needed a runtime (a "bridge"), and where it stops: no classes yet, because C# expects a
> garbage collector and Blood has none. It is not faster than .NET in my one test. MIT.

## r/dotnet

> **A C# subset that compiles to a 236 KB native program through Blood, and what it cannot do**
>
> An experiment, not a product. Static methods, numbers, strings, arrays, enums, structs, a small window library.
> Anything else stops the build with the file and the line. The interesting part is the plan for objects without a
> garbage collector, in the roadmap. Blood is pre-alpha and made by Anomaly; this is not theirs.

## Text for people who cannot see the picture

- **The landing picture:** dark, with a red drop and the words "Write C#. Ship Blood." On the left, a C# file called
  Counter.cs with a struct, an enum, a Draw method and an On method. A red arrow points right, to a terminal where
  `sangre build Counter.cs` makes a program called `counter`. Below it, three boxes: "1.4 MB, a window app", "0 runtimes
  to install", "0 new languages to learn".
- **The parts:** six boxes in a row, with arrows: your .cs file, Roslyn, Sangre, the Blood source with the Sangre runtime, the Blood compiler, the native program.
