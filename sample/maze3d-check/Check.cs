// Runs sample/maze3d under .NET: 200 frames with the keys below, and one line that sums up every pixel of ten of
// them and where the walk ended. test.sh asks maze3d.wasm for the same line.
var screen = new int[640 * 480 + 4]; long sum = 0; int won = 0;
int[] keys = [2, 2, 6, 2, 4, 4, 2, 3, 1, 2, 2, 8, 6, 2, 2, 2, 5, 2, 2, 2];
for (int f = 0; f < 200; f++)
{
    won += Maze3d.Render(screen, 16 + f % 7, keys[f / 10]);
    if (f % 20 == 19) foreach (var p in screen) sum = (sum * 31 + (uint)p) % 1000000007;
}
Console.WriteLine($"{sum} {won} {screen[640 * 480]} {screen[640 * 480 + 1]} {screen[640 * 480 + 2]} {screen[640 * 480 + 3]}");
