// Pictures made smaller, in the program itself: no image service beside it.
using System;
using Sangre;

static class Shrink
{
    static void Main()
    {
        var dir = Environment.GetEnvironmentVariable("FOLDER") ?? "out/shrink";
        Console.WriteLine($"a wide picture as png:      {Pictures.Fit(dir + "/wide.png", dir + "/a.png", 128, 128, "png")}");
        Console.WriteLine($"the same as jpeg:           {Pictures.Fit(dir + "/wide.png", dir + "/a.jpg", 128, 128, "jpeg")}");
        Console.WriteLine($"the same as webp:           {Pictures.Fit(dir + "/wide.png", dir + "/a.webp", 128, 128, "webp")}");
        Console.WriteLine($"a tall one, see-through:    {Pictures.Fit(dir + "/tall.png", dir + "/b.jpg", 100, 100, "jpeg")}");
        Console.WriteLine($"the jpeg made smaller again: {Pictures.Fit(dir + "/a.jpg", dir + "/c.webp", 16, 16, "webp")}");
        Console.WriteLine($"the webp read back:         {Pictures.Fit(dir + "/a.webp", dir + "/g.png", 64, 64, "png")}");
        Console.WriteLine($"never made larger:          {Pictures.Fit(dir + "/a.png", dir + "/d.png", 2000, 2000, "png")}");
        Console.WriteLine($"not a picture:              \"{Pictures.Fit(dir + "/not.png", dir + "/e.png", 64, 64, "png")}\"");
        Console.WriteLine($"no such file:               \"{Pictures.Fit(dir + "/none.png", dir + "/f.png", 64, 64, "png")}\"");
    }
}
