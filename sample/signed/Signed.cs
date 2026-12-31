using System;
using Sangre;

// A signature anyone can check: ES256, the kind a JSON Web Token carries. The key below is a test value.
static class Signed
{
    static void Main()
    {
        var key = "c9afa9d845ba75166b5c215767b1d6934e50c3db36e89b127b8a622b120f6721";   // RFC 6979 A.2.5's test key
        var open = Secret.PublicKey(key);
        Console.WriteLine($"public key: {open}");
        var signature = Secret.Sign(key, "sample");
        Console.WriteLine($"signature: {signature.Length} letters; checks: {Secret.Signed(open, "sample", signature)}");
        Console.WriteLine($"another text: {Secret.Signed(open, "sample!", signature)}; another key: {Secret.Signed(Secret.PublicKey(Secret.SigningKey()), "sample", signature)}");
        // Signed elsewhere, by the RFC itself: r and s of A.2.5 for "sample" with SHA-256.
        var known = "79SLKqy2qP0RQN2c1F6B1p0sh3tWqvmRw00OqE6vNxb3yxyULWV8QdQ2x6G24p9l8-kA27mv9AZNxKsvhDrNqA";
        Console.WriteLine($"the RFC's own signature: {Secret.Signed(open, "sample", known)}");
        Console.WriteLine($"broken input: {Secret.Signed("x.y", "sample", known)} {Secret.Signed(open, "sample", "abc")} '{Secret.Sign("12", "sample")}' '{Secret.PublicKey("zz")}'");
        var made = Secret.SigningKey();
        Console.WriteLine($"a new key: {made.Length} letters; signs and checks: {Secret.Signed(Secret.PublicKey(made), "hola", Secret.Sign(made, "hola"))}");
        var packed = Secret.Encode("{\"alg\":\"ES256\",\"año\":2026}");
        Console.WriteLine($"{packed} -> {Secret.Decode(packed)}; not base64: '{Secret.Decode("@@")}'");
    }
}
