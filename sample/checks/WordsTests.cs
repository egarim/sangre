using System.Collections.Generic;
using Xunit;

public class WordsTests
{
    [Fact]
    public static void CountsWords()
    {
        Assert.Equal(3, Words.Count("one  two three"));
        Assert.Equal(0, Words.Count(""));
    }

    [Fact]
    public static void FindsTheLongest()
    {
        Assert.Equal("three", Words.Longest(new List<string> { "one", "three", "two" }));
        Assert.True(Words.Longest(new List<string>()) == "");
    }
}
