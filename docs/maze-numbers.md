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

## Second round, 31 December 2026: every pixel in the C#

Two more C# mazes appeared with smaller files, and both paint the whole picture inside the WebAssembly. So does
[sample/maze3d](../sample/maze3d) now: sky, walls with seams, a checkered floor, a small map, walking and bumping
into walls, at 640 x 480. The page only copies the pixels to the screen and passes the arrow keys.

| | WebAssembly | With the page |
| --- | --- | --- |
| Sangre, `sample/maze3d` | **1,530 bytes** | 2,915 bytes |
| Zero C#, "Beacon" (its author's numbers) | 1,579 bytes | 3,331 bytes |
| Michal Strehovský's maze (his numbers) | about 3,000 bytes | about 5,500 bytes |

What it took:

- **A `Span<int>` parameter** in Sangre, for memory the page owns. The others use pointers; this is checked: writing
  past the end stops the program instead of writing there.
- **Binaryen** after Blood, to drop what the public method cannot reach: 3,431 bytes before, 1,530 after. `sangre
  build --wasm` does it when Binaryen is installed.
- **No sine or cosine**: the facing direction is turned a little each frame and pulled back to length one. Both other
  mazes avoid them too (one borrows them from the page).
- **`float` instead of `double`, shifts instead of divisions**, and no test that can never fail.

How it was checked: 200 frames walked with the same keys under .NET and in the `.wasm` leave the same pixels and the
same position (`test.sh`). In Node one frame takes about 1.1 ms. It was opened in a browser and walked.

What is not the same as theirs: it is our own maze and look, not a copy of either. Beacon also draws a sun and a
gate; this one draws a red exit square. The three are the same kind of program, not the same program.

The first maze, built the same way, is now 895 bytes (it was 2,809): the page paints, the C# answers one column.

## What it does not do

- Only numbers and `bool` cross between the page and the C#, and the C# keeps nothing between two calls.
- Walls are flat colours; there are no textures.
