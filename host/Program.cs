// Runs every function twice: the C# original on .NET, and its Blood build through P/Invoke.
using System.Diagnostics;
using Native = BloodNative.Logic;

var checks = 0;
void Same<T>(string what, T dotnet, T blood) where T : notnull
{
    checks++;
    if (!dotnet.Equals(blood)) throw new Exception($"MISMATCH {what}: .NET={dotnet} Blood={blood}");
}

for (var i = 0; i <= 90; i++) Same($"Fib({i})", Logic.Fib(i), Native.Fib(i));
Same("Fib(200) wraps", Logic.Fib(200), Native.Fib(200));
for (long n = -5; n < 2000; n++) Same($"IsPrime({n})", Logic.IsPrime(n), Native.IsPrime(n));
Same("CountPrimes", Logic.CountPrimes(50_000), Native.CountPrimes(50_000));
for (long a = -30; a < 30; a++) for (long b = -30; b < 30; b++) Same($"Gcd({a},{b})", Logic.Gcd(a, b), Native.Gcd(a, b));
for (long n = 1; n < 3000; n++) Same($"CollatzSteps({n})", Logic.CollatzSteps(n), Native.CollatzSteps(n));
for (var r = 0; r < 200; r++) Same($"Hash({r})", Logic.Hash(0xDEADBEEFCAFEUL * (ulong)r, r), Native.Hash(0xDEADBEEFCAFEUL * (ulong)r, r));
for (var x = 0.0; x < 500; x += 0.37) Same($"Sqrt({x})", Logic.Sqrt(x), Native.Sqrt(x));
foreach (var big in new[] { 0L, 1, -1, 5_000_000_000, -5_000_000_000, long.MaxValue, long.MinValue, 300 })
    Same($"Narrow({big})", Logic.Narrow(big, -7.9), Native.Narrow(big, -7.9));
Same("Div", Logic.Div(7, -2), Native.Div(7, -2));

// A Blood trap must surface as an exception, never as a silent 0.
try { Native.Div(1, 0); throw new Exception("Div(1, 0) did not trap"); }
catch (InvalidOperationException e) { Console.WriteLine($"trap check ok: {e.Message}"); checks++; }
Same("call after trap", Logic.Div(8, 2), Native.Div(8, 2));

Console.WriteLine($"{checks} checks passed: .NET and Blood agree");

var sw = Stopwatch.StartNew(); var p1 = Logic.CountPrimes(3_000_000); var tNet = sw.Elapsed;
sw.Restart(); var p2 = Native.CountPrimes(3_000_000); var tBlood = sw.Elapsed;
Console.WriteLine($"CountPrimes(3,000,000) = {p1}/{p2}: .NET {tNet.TotalMilliseconds:F0} ms, Blood {tBlood.TotalMilliseconds:F0} ms");
