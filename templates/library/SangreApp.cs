// No Main: every public method becomes a native function, with C# bindings in Native.g.cs.
public static class SangreApp
{
    public static long Add(long a, long b) => a + b;
}
