using System;
using System.Text;
using System.Threading;

// A ring of light turning in the terminal, in full colour. Plain C#: `sangre build Donut.cs` makes it native.
static class Donut
{
    const int W = 80, H = 44;   // in pixels: each character shows two, one over the other

    static void Main()
    {
        var light = new double[W * H];   // how bright the ring is at each pixel; under 0 where there is no ring
        var depth = new double[W * H];
        var screen = new StringBuilder();
        Console.Write("\u001b[2J\u001b[?25l");
        for (var frame = 0; frame < 1500; frame++)
        {
            for (var i = 0; i < W * H; i++) { light[i] = -1; depth[i] = 0; }
            double sinA = Math.Sin(frame * 0.04), cosA = Math.Cos(frame * 0.04), sinB = Math.Sin(frame * 0.02), cosB = Math.Cos(frame * 0.02);
            for (var t = 0; t < 90; t++)
            {
                double cosT = Math.Cos(t * 0.07), sinT = Math.Sin(t * 0.07);
                for (var p = 0; p < 315; p++)
                {
                    double cosP = Math.Cos(p * 0.02), sinP = Math.Sin(p * 0.02);
                    double ring = 2 + cosT;
                    double x = ring * (cosB * cosP + sinA * sinB * sinP) - sinT * cosA * sinB;
                    double y = ring * (sinB * cosP - sinA * cosB * sinP) + sinT * cosA * cosB;
                    double near = 1 / (5 + cosA * ring * sinP + sinT * sinA);
                    int px = (int)(W / 2 + 30 * near * x), py = (int)(H / 2 - 30 * near * y);
                    if (px < 0 || px >= W || py < 0 || py >= H || near <= depth[py * W + px]) continue;
                    double lit = cosP * cosT * sinB - cosA * cosT * sinP - sinA * sinT + cosB * (cosA * sinT - cosT * sinA * sinP);
                    depth[py * W + px] = near;
                    light[py * W + px] = Math.Max(0.06, lit / 1.42);
                }
            }

            screen.Clear();
            screen.Append("\u001b[H");
            int ink = -1, paper = -1;
            for (var row = 0; row < H / 2; row++)
            {
                for (var col = 0; col < W; col++)
                {
                    int top = Colour(light[row * 2 * W + col], col, row * 2, frame), bottom = Colour(light[(row * 2 + 1) * W + col], col, row * 2 + 1, frame);
                    if (top != ink) { screen.Append($"\u001b[38;2;{top / 65536};{top / 256 % 256};{top % 256}m"); ink = top; }
                    if (bottom != paper) { screen.Append($"\u001b[48;2;{bottom / 65536};{bottom / 256 % 256};{bottom % 256}m"); paper = bottom; }
                    screen.Append("▀");
                }
                screen.Append("\u001b[0m\n");
                ink = -1;
                paper = -1;
            }
            screen.Append($"\u001b[38;2;229;56;59m  SANGRE\u001b[0m  written in C#, running native through Blood   frame {frame}   ");
            Console.Write(screen.ToString());
            Thread.Sleep(16);
        }
        Console.WriteLine("\u001b[0m\u001b[?25h");
    }

    // The colour of one pixel, as red * 65536 + green * 256 + blue.
    static int Colour(double lit, int x, int y, int frame)
    {
        if (lit < 0)   // no ring here: a slow dark red plasma
        {
            double wave = Math.Sin(x * 0.11 + frame * 0.05) + Math.Sin(y * 0.19 - frame * 0.03) + Math.Sin((x + y) * 0.07 + frame * 0.02);
            int glow = (int)((wave + 3) * 9);
            return (6 + glow) * 65536 + 2 * 256 + 5 + glow / 5;
        }
        int red = (int)(60 + 195 * lit), green = (int)(235 * lit * lit * lit), blue = (int)(30 * lit + 200 * lit * lit * lit * lit * lit);
        return red * 65536 + green * 256 + blue;
    }
}
