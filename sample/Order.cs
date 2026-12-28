// Strings compare and sort as in .NET: letters before case ("a" < "A" < "b"), signs before digits before letters.
using System;
using System.Collections.Generic;
using System.Linq;

static class Order
{
    static void Main()
    {
        // every pair of these, compared: the result must be what .NET says
        var words = new List<string> { "pera", "Uva", "uva", "a-b", "ab", "10", "9", "Ab", "aB", "", "a", "A", "a b", "a_b", "Zeta", "zeta", "zebra",
            "x.y", "x,y", "x(1)", "x[1]", "x1", "X1", "hello world", "Hello World", "hello-world", "b", "B", "#tag", "$5", "5%", "a+b", "a=b", "~end", "co-op", "coop", "Coop", "COOP", "cOOP" };
        var line = "";
        var sum = 0;
        for (var i = 0; i < words.Count; i++)
        {
            for (var j = 0; j < words.Count; j++)
            {
                var c = words[i].CompareTo(words[j]);
                sum += c * (i + 1) + string.Compare(words[j], words[i]);
                line += c < 0 ? "<" : c > 0 ? ">" : "=";
            }
            line += " ";
        }
        Console.WriteLine(line);
        Console.WriteLine(sum);
        var sorted = new List<string>(words);
        sorted.Sort();
        Console.WriteLine(string.Join("|", sorted));
        Console.WriteLine(string.Join("|", words.OrderBy(w => w).ToList()));
        Console.WriteLine(string.Join("|", words.OrderByDescending(w => w).ToList()));
    }
}
