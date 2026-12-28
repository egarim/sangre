# The demo, step by step

Double-click `Start.command`. It opens a terminal in this folder where `sangre` works, checks the install
(`sangre doctor`: every row must say `ok`), clears old builds and opens the presentation in the browser.

In the presentation: F for full screen, ↓ or space for the next slide, ↑ to go back, C hides the red "LIVE" cues.
A click on a LIVE cue copies its command.

| Slide | Say | Type |
|---|---|---|
| 5 · Demo 1 | One file, one command. | `cd 1-hello` then `sangre build Hello.cs` then `./out/hello/hello` then `ls -lh out/hello/hello` |
| 8 · Demo 2 | This is the C# you write every day. | `cd ../2-real-csharp` then `sangre build Orders.cs` then `./out/orders/orders` |
| 9 · The proof | The same file on .NET and native. | `../same.sh Orders.cs` |
| 10 · Demo 3 | A real window, 1.4 MB. | `cd ../3-window` then `sangre app Counter.cs out --name Counter` then `open out/Counter.app` |
| 11 · Demo 4 | The IDE is written in C# too. | `open -a "Sangre Studio"` |
| Any time · the flashy one | A ring of light, 60 lines of C#, native. | `cd ../4-animation` then `sangre build Donut.cs` then `./out/donut/donut` (Ctrl+C stops it; the window needs 80 columns and 24 rows) |
| Any time · the controls | Every control Sangre has, in one window. | `cd ../5-controls` then `sangre app Gallery.cs out --name Gallery` then `open out/Gallery.app` |
| Any time · do they agree? | The same file on .NET and native, line by line. | `../same.sh Hello.cs` in `1-hello`, or with any file of yours |

Good moments to change something live:

- In `1-hello/Hello.cs`, change the text and build again: it takes a few seconds.
- In `2-real-csharp/Orders.cs`, add an order for a new customer and run `../same.sh Orders.cs` again.
- In `3-window/Counter.cs`, change `"Reset"` to another word, or `Kind.Danger` to `Kind.Secondary`.
- Break something on purpose (`Console.WriteLine(DateTime.Now);`): Sangre says the file, the line and why.
