# You do not learn Blood. Your C# does.

*Launch article. For the project blog, dev.to or LinkedIn. About 650 words. Cover: `docs/media/landing.svg`.*

A new language came out on December 22, 2026. It is called Blood. Its programs are small and native, there is no garbage
collector and no runtime, and it compiles very fast. Within days, everybody was talking about it.

I liked what it makes. I did not want to learn it.

That is not laziness. I have written C# for many years. It is well defined, the tools are excellent, and I think in it.
A new language costs months before you are good at it. This one is also pre-alpha: it changes almost every day.

So I asked a different question. **What if C# stays the language, and Blood is only the compile target?**

## What it looks like

You write a normal C# file.

```csharp
static void Main()
{
    int[] xs = { 1, 2, 3 };
    Console.WriteLine($"sum = {Sum(xs)}");
}
```

Then one command:

```bash
./sangre.sh build Demo.cs
```

Sangre translates the file to Blood. Blood makes a native program. The console sample is 236 KB, and it needs nothing
but the operating system. A window app with buttons and a switch is 1.4 MB.

## It is not a word-for-word translation

Some ideas exist in both languages: a loop, a number, an `if`. Those are translated.

Some exist only in C#. Blood has no `Math.Abs`. C# prints `100.0` as "100", and Blood prints "100.0". For those we build
the missing piece once, the C# way, in a small runtime. We call that the bridge.

And some exist only in Blood, such as its native windows. Those get a C# face: a `struct` for what the window shows, an
`enum` for what the user can do, one method that draws and one that changes. A whole window app is 24 lines.

When a piece is missing, we do not bend your C#. We build the piece.

## How do you trust it?

A translator that is almost right is worse than no translator. So the test is simple. The same C# file runs twice: once
on .NET, once through Blood. Then everything is compared.

For the library sample that is 10,260 results: prime numbers, integer overflow that wraps around as C# says it must,
casts that cut numbers, square roots. For the console sample it is every line the program prints. They are all the same.

And when you write C# that Sangre does not know yet, it does not guess. It stops and says:

```text
Orders.cs(5): sangre does not support 'TryStatement' yet
```

## What it is not

It is an experiment. Good to know:

- It is **a small part of C#**: static methods, numbers, text, arrays, enums and simple structs. No classes, no `List`, no
  files, no exceptions yet.
- **It is not faster than .NET.** In the one test we ran, both took about 0.3 seconds. .NET is very good. What you gain is
  size, start-up, and nothing to install.
- Classes are the hard part. C# expects a garbage collector, and Blood has none. The plan is to build C#'s idea of an
  object in the runtime, first the simple way and then a cheaper way where that is safe. It is in the roadmap, and it is
  not done.
- It has run on one Mac. Blood is made by Anomaly; Sangre makes Blood programs from C#, so you do not have to learn a new language.

## Try it

```bash
git clone https://github.com/egarim/sangre && cd sangre
./test.sh
```

You need the .NET 10 SDK and Blood. Then open `sample/Hello.cs`, change something, and build it again.

**Write C#. Ship Blood.**

*Sangre is the Spanish word for blood. It was written with the help of AI tools. The code is open source (MIT):
https://github.com/egarim/sangre*
