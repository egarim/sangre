// Two names for one object, as C# has them: `var box = shelf.Boxes[i];` and a change through `box` is seen on the shelf.
// `sangre build sample/Names.cs` makes a native executable; test.sh compares it with .NET.
using System;
using System.Collections.Generic;

class Box
{
    public int N;
    public string Name = "";
    public List<string> Tags = new List<string>();
}

class Shelf
{
    public List<Box> Boxes = new List<Box>();
    public int Front;
}

static class Names
{
    static void Bump(Box b) { b.N += 10; }

    static void Rename(Shelf shelf, string name)
    {
        var box = shelf.Boxes[shelf.Front];
        box.Name = name;
        shelf.Front = 0;          // the name keeps meaning the same box
        box.N += 100;
        var tags = box.Tags;
        tags.Add("renamed");
        tags.Add(name);
    }

    static void Main()
    {
        var list = new List<Box> { new Box(), new Box() };
        var b = list[0];
        b.N = 5;
        Console.WriteLine(list[0].N);
        foreach (var x in list) x.N++;
        Console.WriteLine($"{list[0].N} {list[1].N}");
        Bump(list[1]);
        Console.WriteLine(list[1].N);
        var c = b;
        c.Name = "shared";
        Console.WriteLine(b.Name + list[0].Name);
        Bump(c);
        Console.WriteLine(list[0].N);

        var shelf = new Shelf();
        shelf.Boxes.Add(new Box());
        shelf.Boxes.Add(new Box());
        shelf.Front = 1;
        Rename(shelf, "second");
        Console.WriteLine($"{shelf.Boxes[0].Name}|{shelf.Boxes[1].Name} {shelf.Boxes[1].N} {shelf.Boxes[1].Tags.Count} {shelf.Boxes[1].Tags[1]} {shelf.Front}");
        for (int i = 0; i < shelf.Boxes.Count; i++)
        {
            var each = shelf.Boxes[i];
            each.N += i;
            if (each.Tags.Count > 0) each.Name += "!";
        }
        Console.WriteLine($"{shelf.Boxes[0].N} {shelf.Boxes[1].N} {shelf.Boxes[1].Name}");
    }
}
