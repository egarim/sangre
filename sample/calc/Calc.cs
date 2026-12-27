// A small library and its tests in one folder. `sangre test sample/calc` builds them natively and runs every [Test].
using System.Collections.Generic;

public static class Calc
{
    public static int Add(int a, int b) => a + b;

    public static int Sum(List<int> numbers)
    {
        var total = 0;
        foreach (var n in numbers) total += n;
        return total;
    }

    public static string Initials(string name)
    {
        var result = "";
        foreach (var word in name.Split(' '))
            if (word != "") result += word.Substring(0, 1).ToUpper();
        return result;
    }
}
