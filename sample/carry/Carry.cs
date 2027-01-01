// What a program needs to keep files in a storage service: a signature (HMAC-SHA256), and a file sent and fetched.
// The signature is checked against the example Amazon publishes for S3 ("GET Object", Signature Version 4).
// The sending and fetching is checked against sample/bytes, run by check.sh as BYTES.
using System;
using System.IO;
using Sangre;

static class Carry
{
    static void Main()
    {
        // Amazon's published example: these are its example key and secret, not anyone's.
        var secret = "wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY";
        var empty = Secret.Digest("");
        var request = $"GET\n/test.txt\n\nhost:examplebucket.s3.amazonaws.com\nrange:bytes=0-9\nx-amz-content-sha256:{empty}\nx-amz-date:20130524T000000Z\n\nhost;range;x-amz-content-sha256;x-amz-date\n{empty}";
        var toSign = $"AWS4-HMAC-SHA256\n20130524T000000Z\n20130524/us-east-1/s3/aws4_request\n{Secret.Digest(request)}";
        var key = Secret.Hmac(Secret.Hmac(Secret.Hmac(Secret.Hmac(Secret.Hex("AWS4" + secret), "20130524"), "us-east-1"), "s3"), "aws4_request");
        Console.WriteLine($"S3 example signature: {Secret.Hmac(key, toSign)}");
        Console.WriteLine($"hex to base64 and back: {Secret.HexToBase64(Secret.Hex("Sangre"))} {Secret.Base64ToHex("U2FuZ3Jl")} \"{Secret.Base64ToHex("not base64!")}\"");

        var to = Environment.GetEnvironmentVariable("BYTES") ?? "";
        var dir = Environment.GetEnvironmentVariable("FOLDER") ?? "out/carry";
        if (to == "") return;
        var (sent, said) = Http.Upload("PUT", to + "/file", new[] { "Content-Type", "image/png" }, dir + "/sent.bin");
        Console.WriteLine($"sent: {sent} {said}");
        var (got, text) = Http.Download(to + "/file", new string[0], dir + "/back.bin");
        Console.WriteLine($"fetched: {got} \"{text}\"");
        var (missing, why) = Http.Download(to + "/nothing-here", new string[0], dir + "/none.bin");
        Console.WriteLine($"a wrong address: {missing}, a file written: {File.Exists(dir + "/none.bin")}");
        var (nobody, _) = Http.Download("http://127.0.0.1:9/file", new string[0], dir + "/none.bin");
        Console.WriteLine($"nobody there: {nobody}");
    }
}
