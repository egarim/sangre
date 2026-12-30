// A maze you walk through, drawn column by column. `sangre build sample/maze --wasm` makes maze.wasm for the page
// next to this file; the page keeps where you stand and asks this file what each column of the screen shows.
using System;

public static class Maze
{
    const int Size = 12;

    static int Wall(int x, int y)
    {
        // 0 is floor; 1 to 3 are walls in three colours.
        int[] map = {
            1,1,1,1,1,1,1,1,1,1,1,1,
            1,0,0,0,2,0,0,0,0,0,0,1,
            1,0,3,0,2,0,3,3,3,0,0,1,
            1,0,3,0,0,0,0,0,3,0,2,1,
            1,0,3,3,3,2,2,0,3,0,2,1,
            1,0,0,0,0,0,2,0,0,0,2,1,
            1,2,2,0,3,0,2,2,2,0,0,1,
            1,0,0,0,3,0,0,0,0,0,3,1,
            1,0,3,3,3,0,2,2,0,0,3,1,
            1,0,0,0,0,0,2,0,0,3,3,1,
            1,0,2,2,0,0,0,0,0,0,0,1,
            1,1,1,1,1,1,1,1,1,1,1,1 };
        if (x < 0 || y < 0 || x >= Size || y >= Size) return 1;
        return map[y * Size + x];
    }

    // Can you stand at (x, y)? Both in thousandths of a square.
    public static bool Free(int x, int y) => Wall(x / 1000, y / 1000) == 0;

    // What column `column` of a screen `width` columns wide shows, standing at (x, y) and looking along `angle`
    // (thousandths of a radian): the wall's height in thousandths of the screen's, times 16, plus its colour
    // (1 to 3, and 4 more when the wall is seen from its darker side).
    public static int Column(int x, int y, int angle, int column, int width)
    {
        double a = angle / 1000.0 + (column - width / 2.0) / width * 1.0;   // a view one radian wide
        double dx = Math.Cos(a), dy = Math.Sin(a), px = x / 1000.0, py = y / 1000.0;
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
        double far = (side == 0 ? tx - ddx : ty - ddy) * Math.Cos(a - angle / 1000.0);   // no fish-eye
        int height = (int)(1000 / (far < 0.05 ? 0.05 : far));
        if (height > 4000) height = 4000;
        return height * 16 + wall + side * 4;
    }
}
