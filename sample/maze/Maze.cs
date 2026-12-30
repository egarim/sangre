// A maze you walk through, drawn column by column. `sangre build sample/maze --wasm` makes maze.wasm for the page
// next to this file; the page keeps where you stand and asks this file what each column of the screen shows.
using System;

public static class Maze
{
    const int Size = 12;

    // The map, one number for each row: two bits for a square, 0 for floor and 1 to 3 for walls in three colours.
    // Row 1 is 1...2......1 read from the left. Numbers, not an array, so that nothing is allocated.
    static int Row(int y)
    {
        switch (y)
        {
            case 1: return 0x400201;
            case 2: return 0x43F231;
            case 3: return 0x630031;
            case 4: return 0x632BF1;
            case 5: return 0x602001;
            case 6: return 0x42A329;
            case 7: return 0x700301;
            case 8: return 0x70A3F1;
            case 9: return 0x7C2001;
            case 10: return 0x4000A1;
            default: return 0x555555;   // a row of walls
        }
    }

    static int Wall(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Size || y >= Size) return 1;
        return (Row(y) >> (x * 2)) & 3;
    }

    // Sine and cosine written here, good to five decimal places. Math.Sin and Math.Cos work too, but in WebAssembly
    // they bring 3,000 bytes with them, more than everything else in the file together.
    static double Sin(double a)
    {
        a -= 6.283185307179586 * Math.Floor(a / 6.283185307179586 + 0.5);   // now from -pi to pi
        if (a > 1.5707963267948966) a = 3.141592653589793 - a;
        if (a < -1.5707963267948966) a = -3.141592653589793 - a;
        double s = a * a;
        return a * (1 - s / 6 * (1 - s / 20 * (1 - s / 42 * (1 - s / 72))));
    }

    static double Cos(double a) => Sin(a + 1.5707963267948966);

    // Can you stand at (x, y)? Both in thousandths of a square.
    public static bool Free(int x, int y) => Wall(x / 1000, y / 1000) == 0;

    // What column `column` of a screen `width` columns wide shows, standing at (x, y) and looking along `angle`
    // (thousandths of a radian): the wall's height in thousandths of the screen's, times 16, plus its colour
    // (1 to 3, and 4 more when the wall is seen from its darker side).
    public static int Column(int x, int y, int angle, int column, int width)
    {
        double a = angle / 1000.0 + (column - width / 2.0) / width * 1.0;   // a view one radian wide
        double dx = Cos(a), dy = Sin(a), px = x / 1000.0, py = y / 1000.0;
        int cx = x / 1000, cy = y / 1000;
        int sx = dx < 0 ? -1 : 1, sy = dy < 0 ? -1 : 1;
        double ddx = Math.Abs(1 / (dx == 0 ? 0.000001 : dx)), ddy = Math.Abs(1 / (dy == 0 ? 0.000001 : dy));
        double tx = (dx < 0 ? px - cx : cx + 1 - px) * ddx, ty = (dy < 0 ? py - cy : cy + 1 - py) * ddy;
        int side = 0, wall = 0;
        while (wall == 0)
        {
            if (tx < ty) { tx += ddx; cx += sx; side = 0; }
            else { ty += ddy; cy += sy; side = 1; }
            wall = Wall(cx, cy);
        }
        double far = (side == 0 ? tx - ddx : ty - ddy) * Cos(a - angle / 1000.0);   // no fish-eye
        int height = (int)(1000 / (far < 0.05 ? 0.05 : far));
        if (height > 4000) height = 4000;
        return height * 16 + wall + side * 4;
    }
}
