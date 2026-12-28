using System.Collections.Generic;
using Sangre;

public static class CalcTests
{
    [Test]
    public static void AddsTwoNumbers()
    {
        Assert.Equal(4, Calc.Add(2, 2));
        Assert.Equal(-1, Calc.Add(2, -3));
    }

    [Test]
    public static void SumsAList()
    {
        Assert.Equal(10, Calc.Sum(new List<int> { 1, 2, 3, 4 }));
        Assert.True(Calc.Sum(new List<int>()) == 0);
    }

    [Test]
    public static void TakesInitials()
    {
        Assert.Equal("JO", Calc.Initials("joche ojeda"));
        Assert.False(Calc.Initials("a b") == "ab");
    }

    [Test]
    public static void WalksALinkedList()
    {
        Assert.Equal(55, Calc.SumTo(10));
        Assert.Equal(0, Calc.SumTo(0));
    }
}
