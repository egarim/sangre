// A maze you walk through, with every pixel painted here: sky, walls, floor and a small map.
// `sangre build sample/maze3d --wasm` makes maze3d.wasm; the page next to this file hands it the screen's memory
// and the arrow keys once per frame. The same file runs under .NET, where the screen is an int[].
using System;

public static class Maze3d
{
    const int W = 640, H = 480, Exit = 10;
    const int State = W * H;   // after the pixels: where you stand and where you face, each times 65536

    // The map, one number for each row: two bits for a square, 0 for floor and 1 to 3 for walls in three colours.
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

    // Nothing asks about a square outside the map: walls close it in, and you cannot stand inside a wall.
    static int Wall(int x, int y) => (Row(y) >> (x * 2)) & 3;

    // Room for a body a little narrower than half a square.
    static bool Open(float x, float y) =>
        Wall((int)(x - 0.2f), (int)(y - 0.2f)) == 0 && Wall((int)(x + 0.2f), (int)(y - 0.2f)) == 0 &&
        Wall((int)(x - 0.2f), (int)(y + 0.2f)) == 0 && Wall((int)(x + 0.2f), (int)(y + 0.2f)) == 0;

    // A pixel is four bytes: red, green, blue, and one more that Render sets to 255, "not see-through".
    static int Rgb(int r, int g, int b) => r | (g << 8) | (b << 16);

    static int Sky(int row) => Rgb(24 + (row >> 1), row >> 4, 12 + (row >> 3));   // black down to a red dusk

    // The floor under the pixel `below` rows under the horizon, along the ray (rx, ry): a checkerboard that fades
    // with distance, and the exit square in red.
    static int Floor(int below, float x, float y, float rx, float ry)
    {
        float depth = 640f / below;
        int hx = (int)(x * 2 + depth * rx), hy = (int)(y * 2 + depth * ry);   // in half squares
        if (hx >> 1 == Exit && hy >> 1 == Exit) return Rgb(220, 31, 58);
        int shade = (((hx + hy) & 1) * 18 + 26) * (below + 64) >> 8;
        return Rgb(shade, shade, shade);
    }

    // A wall pixel: `kind` picks the colour, `u` (0 to 63) is how far along the square, `light` is 0 to 255.
    static int WallColor(int kind, int u, int below, int light)
    {
        if (u < 2 || below == 0) light >>= 2;   // a seam down each square and a line at eye level
        int paint = kind == 2 ? 0x847878 : kind == 3 ? 0x3A1FDC : 0xECECEC;   // blue, green, red
        return Rgb((paint & 255) * light >> 8, ((paint >> 8) & 255) * light >> 8, (paint >> 16) * light >> 8);
    }

    // The small map in the corner, four pixels to a square.
    static int Map(int column, int row, float x, float y)
    {
        int cx = (column - 8) >> 2, cy = (row - 8) >> 2;
        if (cx == (int)x && cy == (int)y) return Rgb(255, 220, 0);
        if (cx == Exit && cy == Exit) return Rgb(220, 31, 58);
        return Wall(cx, cy) != 0 ? Rgb(200, 200, 200) : Rgb(16, 16, 16);
    }

    // One frame. `screen` holds 640 x 480 pixels and four more numbers; `ms` is the time since the last frame;
    // `keys` has one bit each for left, up, right and down. Gives 1 once you stand on the exit.
    public static int Render(Span<int> screen, int ms, int keys)
    {
        float fy = screen[State + 3] / 65536f, fx = screen[State + 2] / 65536f;   // the last one first: one check of the size covers all four
        float x = screen[State] / 65536f, y = screen[State + 1] / 65536f;
        if (x == 0) { x = 1.5f; y = 1.5f; fx = 1; }   // the first frame: memory starts as zeros

        // Turn a little, then pull the facing direction back to length one. No sine or cosine anywhere.
        int steer = ((keys >> 2) & 1) - (keys & 1), go = ((keys >> 1) & 1) - ((keys >> 3) & 1);
        float turn = steer * ms * 0.0025f, walk = go * ms * 0.003f;
        float tx = fx - fy * turn, ty = fy + fx * turn, fix = 1.5f - 0.5f * (tx * tx + ty * ty);
        fx = tx * fix; fy = ty * fix;
        float nx = x + fx * walk, ny = y + fy * walk;
        if (Open(nx, y)) x = nx;      // one direction at a time, so you slide along a wall
        if (Open(x, ny)) y = ny;
        screen[State] = (int)(x * 65536); screen[State + 1] = (int)(y * 65536);
        screen[State + 2] = (int)(fx * 65536); screen[State + 3] = (int)(fy * 65536);

        for (int c = 0; c < W; c++)
        {
            // The ray through this column. Its part along the facing direction is one, so `far` below is depth.
            // A ray that runs along the grid never crosses it: one divided by zero is "never", which is right.
            float side = (c - W / 2) / 640f, rx = fx - fy * side, ry = fy + fx * side;
            int cx = (int)x, cy = (int)y, sx = rx < 0 ? -1 : 1, sy = ry < 0 ? -1 : 1;
            float ddx = sx / rx, ddy = sy / ry;   // never negative
            // "Never" times nothing is not a number, and loses every comparison below: right for the first of the two.
            float nextX = (rx < 0 ? x - cx : cx + 1 - x) * ddx;
            float nextY = ry == 0 ? ddy : (ry < 0 ? y - cy : cy + 1 - y) * ddy;
            int face = 0, kind = 0;
            float far = 0;
            while (kind == 0)
            {
                if (nextX < nextY) { far = nextX; nextX += ddx; cx += sx; face = 0; }
                else { far = nextY; nextY += ddy; cy += sy; face = 1; }
                kind = Wall(cx, cy);
            }
            int u = (int)((face == 0 ? y + far * ry : x + far * rx) * 64) & 63;
            int light = (int)(255 / (1 + far * 0.5f));
            if (face == 1) light -= light >> 2;
            int half = (int)(320 / far);

            for (int r = 0; r < H; r++)
            {
                int below = r - H / 2, color = 0;
                if (c >= 8 && c < 56 && r >= 8 && r < 56) color = Map(c, r, x, y);
                else if (below < -half) color = Sky(r);
                else if (below > half) color = Floor(below, x, y, rx, ry);
                else color = WallColor(kind, u, below, light);
                screen[r * W + c] = color | (255 << 24);
            }
        }
        return (int)x == Exit && (int)y == Exit ? 1 : 0;
    }
}
