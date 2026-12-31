// Places in the store: what is near a point, nearest first, and what is inside a box.
// PostGIS is the rule: pairs.txt holds 2,522 pairs of points and pairs.postgis.txt what PostGIS 3.7 answers
// for each (ST_Distance on geography). test.sh checks every line this prints against it, to the millimetre.
//   ./sangre.sh build sample/places && (cd sample/places && ../../out/places/places)
using System;
using System.IO;
using Sangre;

static class Places
{
    static string Db(string method, string path, string body) => Store.Answer(method, "app://db" + path, body);
    static double Num(string text) => Json.Number($"[{text}]", "0");   // double.Parse is not in Sangre yet
    static string Names(string found)
    {
        var names = "";
        for (var i = 0; i < Json.Count(found, ""); i++)
            names += (i == 0 ? "" : ", ") + Json.Text(found, $"{i}.name") + (Json.Raw(found, $"{i}.distanceMetres") == "" ? "" : " " + Json.Raw(found, $"{i}.distanceMetres"));
        return names == "" ? "nothing" : names;
    }

    static void Main()
    {
        foreach (var line in File.ReadAllLines("pairs.txt"))
        {
            var p = line.Split(" ");
            if (p.Length != 4) continue;
            var mm = (long)Math.Floor(Geo.Metres(Num(p[0]), Num(p[1]), Num(p[2]), Num(p[3])) * 1000.0 + 0.5);
            Console.WriteLine($"{mm}");
        }

        Db("POST", "/shops", "{\"name\":\"San Salvador\",\"lng\":-89.2182,\"lat\":13.6929}");
        Db("POST", "/shops", "{\"name\":\"Santa Tecla\",\"lng\":-89.2797,\"lat\":13.6769}");
        Db("POST", "/shops", "{\"name\":\"Santa Ana\",\"lng\":-89.5597,\"lat\":13.9942}");
        Db("POST", "/shops", "{\"name\":\"London\",\"lng\":-0.1278,\"lat\":51.5074}");
        Db("POST", "/shops", "{\"name\":\"Suva\",\"lng\":178.4419,\"lat\":-18.1416}");
        Db("POST", "/shops", "{\"name\":\"Apia\",\"lng\":-171.7514,\"lat\":-13.8507}");
        Db("POST", "/shops", "{\"name\":\"no place\"}");
        Db("POST", "/shops", "{\"name\":\"text for a place\",\"lng\":\"-89.2\",\"lat\":\"13.7\"}");
        Console.WriteLine("10 km around San Salvador: " + Names(Db("GET", "/shops?near=lng,lat,-89.2182,13.6929,10000", "")));
        Console.WriteLine("100 km around it: " + Names(Db("GET", "/shops?near=lng,lat,-89.2182,13.6929,100000", "")));
        Console.WriteLine("the second of those: " + Names(Db("GET", "/shops?near=lng,lat,-89.2182,13.6929,100000&limit=1&skip=1", "")));
        Console.WriteLine("everything, from London: " + Names(Db("GET", "/shops?near=lng,lat,-0.1278,51.5074,40075000", "")));
        Console.WriteLine("El Salvador in a box: " + Names(Db("GET", "/shops?box=lng,lat,-90.2,13.1,-87.6,14.5", "")));
        Console.WriteLine("a box across the date line: " + Names(Db("GET", "/shops?box=lng,lat,170,-25,-165,-10", "")));
        Console.WriteLine("in the box and near: " + Names(Db("GET", "/shops?box=lng,lat,-90.2,13.1,-87.6,14.5&near=lng,lat,-89.2182,13.6929,10000", "")));
        Console.WriteLine("near, and the name starts with Santa: " + Names(Db("GET", "/shops?near=lng,lat,-89.2182,13.6929,100000&where=[name] startswith 'Santa'", "")));
    }
}
