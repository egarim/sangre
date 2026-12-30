# The maze in WebAssembly: the numbers

Measured on 30 December 2026 on a Mac Studio (Apple silicon), Blood 0.0.25, `wasm-ld` from Homebrew's `lld`.
The sample is [sample/maze](../sample/maze); the build is `sangre build sample/maze --wasm`.

## How the file got small

| Step | `maze.wasm` |
| --- | --- |
| First build, Blood's default settings | 13,701 bytes |
| Built for size (`--opt z`, full LTO): what `--wasm` does now | 7,628 bytes |
| The map as plain numbers instead of an array, so nothing is allocated | 5,816 bytes |
| Sine and cosine written in the C# instead of `Math.Sin` and `Math.Cos` | **2,809 bytes** |

- Nothing was edited by hand after Sangre: each step is a change to the C# or to the build settings.
- `Math.Sin` and `Math.Cos` cost about 3,200 bytes in WebAssembly, more than the rest of the file together.
- An almost empty library (one method that compares two numbers) is 1,888 bytes. That is Blood's floor today, so
  the maze itself is about 900 bytes.
- The file imports nothing from the page.

## The whole demo

| | Bytes |
| --- | --- |
| `maze.wasm` | 2,809 |
| `index.html`, with its JavaScript | 2,183 |
| Total | 4,992 |

The demo this answers (Michal Strehovský's "minimaze") states about 3 kB of WebAssembly, 2 kB of JavaScript and
486 bytes of HTML. Those are its author's numbers, not measured here.

## Same answers everywhere

- The same `Maze.cs` gives the same numbers under .NET, as a native library and as WebAssembly. `test.sh` checks it.
- The same Blood source as a native Mac library: 151,610 bytes (measured on the first version of the sample).
- Speed, in Node, on the 7,628-byte build: 1,000 frames of 320 columns in 33 ms. Not measured again afterwards.

## What it does not do

- Only numbers and `bool` cross between the page and the C#, and the C# keeps nothing between two calls.
- Walls are flat colours; there are no textures.
