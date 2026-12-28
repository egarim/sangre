// A small library and its xUnit tests in one folder: `dotnet test sample/checks` runs them on .NET,
// `sangre test sample/checks` builds them natively.
using System.Collections.Generic;

public static class Words
{
    public static int Count(string text)
    {
        var count = 0;
        foreach (var word in text.Split(' '))
            if (word != "") count++;
        return count;
    }

    public static string Longest(List<string> words)
    {
        var best = "";
        foreach (var word in words)
            if (word.Length > best.Length) best = word;
        return best;
    }
}
