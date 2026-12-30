using Sangre;

// The numbers are what .NET gives for the same calls. `sangre test sample/maze` checks the native build against
// them, and test.sh asks the WebAssembly build the same questions.
public static class MazeTests
{
    [Test]
    public static void KnowsFloorFromWall()
    {
        Assert.True(Maze.Free(1500, 1500));
        Assert.False(Maze.Free(500, 500));
    }

    [Test]
    public static void SeesTheSameWallsAsDotNet()
    {
        Assert.Equal(7237, Maze.Column(1500, 1500, 300, 0, 120));
        Assert.Equal(6434, Maze.Column(1500, 1500, 300, 40, 120));
        Assert.Equal(14599, Maze.Column(1500, 1500, 300, 80, 120));
        Assert.Equal(25507, Maze.Column(1500, 1500, 300, 119, 120));
        Assert.Equal(22359, Maze.Column(5500, 5500, -2000, 10, 320));
    }
}
