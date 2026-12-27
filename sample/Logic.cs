// Plain C#. This file is the single source: it runs on .NET as-is,
// and cs2blood translates it to Blood for a native build.
public static class Logic
{
    public static long Fib(int n)
    {
        long a = 0, b = 1;
        for (int i = 0; i < n; i++)
        {
            long t = a + b;
            a = b;
            b = t;
        }
        return a;
    }

    public static bool IsPrime(long n)
    {
        if (n < 2) return false;
        for (long d = 2; d * d <= n; d++)
            if (n % d == 0) return false;
        return true;
    }

    public static int CountPrimes(int limit)
    {
        var count = 0;
        for (int i = 0; i <= limit; i++)
        {
            if (!IsPrime(i)) continue;
            count++;
        }
        return count;
    }

    static long GcdCore(long a, long b) => b == 0 ? a : GcdCore(b, a % b);

    public static long Gcd(long a, long b)
    {
        if (a < 0) a = -a;
        if (b < 0) b = -b;
        return GcdCore(a, b);
    }

    public static int CollatzSteps(long n)
    {
        int steps = 0;
        while (n != 1)
        {
            n = n % 2 == 0 ? n / 2 : 3 * n + 1;
            steps++;
        }
        return steps;
    }

    // Relies on C# wrap-around overflow and implicit int -> uint/ulong widening.
    public static uint Hash(ulong seed, int rounds)
    {
        uint h = 2166136261;
        for (int i = 0; i < rounds; i++)
        {
            h ^= (uint)(seed >> (i % 8 * 8)) & 0xFF;
            h *= 16777619;
            seed = seed * 6364136223846793005 + 1442695040888963407;
        }
        return h;
    }

    public static double Sqrt(double x)
    {
        if (x <= 0) return 0;
        double g = x / 2;
        for (int i = 0; i < 40; i++) g = (g + x / g) / 2;
        return g;
    }

    public static int Narrow(long big, double d) => (int)big + (int)d + (byte)big;

    public static int Div(int a, int b) => a / b;
}
