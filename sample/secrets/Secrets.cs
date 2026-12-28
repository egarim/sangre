// Passwords, tokens and a file carried as text. A hash and a token differ on every run, so only what must hold is printed.
using System;
using System.IO;
using Sangre;

static class Secrets
{
    static void Main()
    {
        var kept = Secret.Hash("correct horse");
        Console.WriteLine($"kept as {kept.Substring(0, 14)}..., {kept.Length} letters; never twice the same: {kept != Secret.Hash("correct horse")}");
        Console.WriteLine($"the right password: {Secret.Check("correct horse", kept)}; a wrong one: {Secret.Check("correct horsf", kept)}; an empty one: {Secret.Check("", kept)}");
        // A hash made elsewhere (Python's hashlib) with the same method: both sides read it.
        var known = "pbkdf2$1000$00112233445566778899aabbccddeeff$4c5805526868c915a4cba43d75ec6b0a07152bb7b9ca30501c96ea0f91886829";
        Console.WriteLine($"a hash made elsewhere: {Secret.Check("correct horse", known)}, and with a wrong password: {Secret.Check("x", known)}; nonsense: {Secret.Check("x", "nonsense")} {Secret.Check("x", "pbkdf2$0$00$00")} {Secret.Check("x", "")}");
        Console.WriteLine($"sha-256 of abc: {Secret.Digest("abc")}");
        var token = Secret.Token();
        Console.WriteLine($"a token: {token.Length} letters, never twice the same: {token != Secret.Token()}");

        var text = Files.ToBase64("sample/media/face.png");
        Console.WriteLine($"a picture as text: {text.Length} letters, starts {text.Substring(0, 12)}; a file that is not there: '{Files.ToBase64("sample/media/nothing.png")}'");
        Directory.CreateDirectory("out");
        Console.WriteLine($"and back: {Files.FromBase64("out/face-copy.png", text)}, {Files.ToBase64("out/face-copy.png") == text}; text that is not base64: {Files.FromBase64("out/bad.png", "@@@")}");
    }
}
