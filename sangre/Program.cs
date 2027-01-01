// Sangre: C# for Blood. Translates a subset of C# to Blood and builds it natively.
// Usage: sangre build <file.cs | folder> [outdir]      (outdir defaults to out/<name>)
//   file has a static Main  -> native executable  <outdir>/<name>   (a window, if Main calls Sangre.App.Run)
//   otherwise               -> native library     <outdir>/lib<name>.dylib + Native.g.cs (C# bindings)
//   otherwise, with --wasm  -> WebAssembly        <outdir>/<name>.wasm
// ponytail: static methods over numbers, bool, string, one-dimensional arrays, enums and plain structs.
// No classes, no .NET library beyond Console.Write/WriteLine and the Sangre.UI facade. Anything outside the subset is a hard error
// with file and line, never a silent guess.
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".blood", "bin", "blood");
var blood = File.Exists(home) ? home : "blood";
if (args is ["doctor"]) return Doctor();
if (args is ["new", var kind and ("console" or "library" or "window"), var name]) return New(kind, name);
// `sangre debug Hello.cs --break Hello.cs:12`: the places to stop are taken out of the arguments first.
var breaks = new List<string>();
for (var i = args.Length - 2; i >= 1; i--)
    if (args[i] == "--break") { breaks.Insert(0, args[i + 1]); args = [.. args[..i], .. args[(i + 2)..]]; }
// `sangre app Studio.cs --name "Sangre Studio" --folder SangreProjects`: what the .app is called, and the folder under home it starts in.
string? appName = null, appFolder = null;
for (var i = args.Length - 2; i >= 1; i--)
    if (args[i] is "--name" or "--folder")
    {
        if (args[i] == "--name") appName = args[i + 1]; else appFolder = args[i + 1];
        args = [.. args[..i], .. args[(i + 2)..]];
    }
// `sangre build <library> --wasm`: WebAssembly for a browser instead of a native library.
var wasm = args.Contains("--wasm");
if (wasm) args = args.Where(a => a != "--wasm").ToArray();
// `sangre build <program> --target linux-x64`: a console program for Linux, built on this machine.
string? target = null;
if (Array.IndexOf(args, "--target") is var targetAt and >= 0 && targetAt + 1 < args.Length) { target = args[targetAt + 1]; args = [.. args[..targetAt], .. args[(targetAt + 2)..]]; }
if (target is not (null or "linux-x64" or "windows-x64" or "web" or "terminal")) { Console.Error.WriteLine($"sangre: --target {target} is not built yet; today it is linux-x64, windows-x64, web or terminal"); return 2; }
// `--target terminal`: the same window drawn in a terminal, for this machine. From here on it is a build like any other.
var terminal = target == "terminal";
if (terminal) target = null;
if (args.Length < 2 || args[0] is not ("build" or "check" or "test" or "debug" or "app"))
{
    Console.Error.WriteLine("usage: sangre build <file.cs | folder> [outdir]   translate and build; a folder means every .cs file in it\n       sangre build <file.cs | folder> --target linux-x64   a console program for Linux: <outdir>/<name>.linux-x64\n       sangre build <file.cs> --target web   a window program for a browser: <outdir>/web\n       sangre build <file.cs> --target terminal   a window program drawn in a terminal: <outdir>/terminal/<name>\n       sangre build <file.cs | folder> --wasm     a library as WebAssembly: <outdir>/<name>.wasm\n       sangre debug <file.cs | folder> --break File.cs:12   run it and show the variables each time that line is reached\n       sangre app <file.cs | folder> [outdir] [--name Name] [--folder Name]   a window program as a macOS .app\n       sangre test <file.cs | folder>             build and run the [Test] methods\n       sangre check <file.cs | folder>            translate only: is this inside what Sangre supports?\n       sangre new console|library|window <Name>   write a starter project (the same as dotnet new sangre-<kind>)\n       sangre doctor                     is everything installed?");
    return 2;
}
// One file, or a folder: every .cs file in it and below, except build output and the project's copy of the UI face.
var sources = Directory.Exists(args[1])
    ? Directory.GetFiles(args[1], "*.cs", SearchOption.AllDirectories).Where(f => Path.GetFileName(f) != "Sangre.UI.cs"
        && !Path.GetRelativePath(args[1], f).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or "out")).Order().ToList()
    : [args[1]];
if (sources.Count == 0) { Console.Error.WriteLine($"sangre: no .cs files in {args[1]}"); return 1; }
var pkg = new string(Path.GetFileNameWithoutExtension(Path.GetFullPath(args[1]).TrimEnd(Path.DirectorySeparatorChar)).ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_').ToArray());
var testing = args[0] == "test";
var outDir = args.Length > 2 ? args[2] : Path.Combine("out", testing ? pkg + "-tests" : pkg);
if (terminal) outDir = Path.Combine(outDir, "terminal");   // beside the window build, not over it
// ponytail: a file with tests in it is left out of a library's build as a whole file; keep tests in files of their own.
if (wasm && sources.Count > 1) sources = sources.Where(f => File.ReadAllText(f) is var text && !text.Contains("[Test]") && !text.Contains("[Fact]")).ToList();
// `#if SANGRE_WEB` in a program marks what is only for the browser build (and `#if !SANGRE_WEB` what is not).
Parse.Options = target == "web" ? CSharpParseOptions.Default.WithPreprocessorSymbols("SANGRE_WEB") : CSharpParseOptions.Default;
var trees = LocalHttp.Apply(Persist.Apply(sources.Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), Parse.Options, path: f)).ToList()));
if (testing)
{
    // `sangre test`: a Main that calls every [Test] method takes the place of the program's own Main.
    var tests = trees.SelectMany(tr => tr.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
        .Where(m => m.AttributeLists.SelectMany(l => l.Attributes).Any(a => a.Name.ToString() is "Test" or "Sangre.Test" or "Fact" or "Xunit.Fact")).ToList();
    if (tests.Count == 0) { Console.Error.WriteLine($"sangre: no [Test] or [Fact] methods in {args[1]}"); return 1; }
    foreach (var m in tests)
        if (!m.Modifiers.Any(x => x.Text == "static") || !m.Modifiers.Any(x => x.Text is "public" or "internal") || m.ParameterList.Parameters.Count > 0 || m.Parent is not ClassDeclarationSyntax)
        {
            Console.Error.WriteLine($"{m.SyntaxTree.FilePath}({m.GetLocation().GetLineSpan().StartLinePosition.Line + 1}): a test method is `public static void Name()` in a class");
            return 1;
        }
    // Each test runs inside its own try: a failed Assert (or any exception) is reported and the next test still runs.
    var calls = string.Concat(tests.Select(m =>
    {
        var full = $"{((ClassDeclarationSyntax)m.Parent!).Identifier.Text}.{m.Identifier.Text}";
        return $"        try {{ {full}(); Console.WriteLine(\"  ok  {full}\"); }}\n        catch (Exception e) {{ failed++; Console.WriteLine(\"  FAILED  \" + e.Message + \"  in {full}\"); }}\n";
    }));
    trees.Add(CSharpSyntaxTree.ParseText($"using System;\nstatic class SangreTests\n{{\n    static void Main()\n    {{\n        var failed = 0;\n{calls}        Console.WriteLine($\"{{{tests.Count} - failed}} of {tests.Count} tests passed\");\n        if (failed > 0) Environment.Exit(1);\n    }}\n}}\n", path: "SangreTests.cs"));
}
// xUnit's [Fact] and Assert are read as Sangre's own, so one test file runs under `dotnet test` and under `sangre test`.
const string XunitFace = "namespace Xunit { public class FactAttribute : System.Attribute { } public static class Assert { public static void Equal<T>(T expected, T actual) { } public static void True(bool condition) { } public static void False(bool condition) { } } }";
var comp = CSharpCompilation.Create(pkg, [.. trees, CSharpSyntaxTree.ParseText("global using System;"), CSharpSyntaxTree.ParseText(XunitFace),
     CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sangre.UI.cs")), path: "Sangre.UI.cs")],
    ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)),
    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
var errors = comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
if (errors.Count > 0) { errors.ForEach(e => Console.Error.WriteLine(e)); return 1; }

Translator t;
var shared = new HashSet<string>();
while (true)
{
    try { t = new Translator(new Models(comp, trees), pkg) { OnlyMain = testing ? "SangreTests" : null, SharedNames = shared, Terminal = terminal }; t.Run(); break; }
    catch (NeedsSharing again) when (shared.Add(again.TypeName)) { } // write the program once more, with that class on the heap
    catch (Unsupported u) { Console.Error.WriteLine(u.Message); return 1; }
}

if (args[0] == "check") { Console.WriteLine($"sangre: {args[1]} is ok: a {(t.IsUi ? "window" : t.IsExe ? "console program" : $"library with {t.Exports.Count} exported methods")}"); return 0; }

Directory.CreateDirectory(outDir);
// Every statement left a mark on the first Blood line it wrote: taken out here, they say which C# line a Blood line is.
var lineMap = new List<(int Blood, string File, int Line)>();
var bloodLines = t.Blood.ToString().Split('\n');
for (var i = 0; i < bloodLines.Length; i++)
{
    var cut = bloodLines[i].IndexOf('\u0001');
    if (cut < 0) continue;
    var mark = bloodLines[i][(cut + 1)..].Split('\u0002');
    lineMap.Add((i + 1, mark[0], int.Parse(mark[1])));
    bloodLines[i] = bloodLines[i][..cut];
}
// A program that serves answers on several threads, and Blood's Env cannot go to them: it reads a copy taken at the start.
string Env(string blood) => t.Served == null ? blood : blood.Replace("std.sys.Env", "SangreEnv").Replace("SANGRE_ENV_AT_START", "std.sys." + "Env.vars()");
File.WriteAllText(Path.Combine(outDir, "lib.blood"), Env(string.Join('\n', bloodLines)));
// The part of the runtime after this mark needs Blood's http package: it goes in only for a program that calls Http.
var runtime = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "runtime.blood")).Split(["// ---- http\n", "// ---- store\n", "// ---- sql\n", "// ---- images\n", "// ---- pictures\n", "// ---- signing\n", "// ---- serve\n", "// ---- page\n", "// ---- terminal\n"], StringSplitOptions.None);
File.WriteAllText(Path.Combine(outDir, "sangre_rt.blood"), Env($"namespace {pkg}\n\n" + runtime[0] + (t.UsesHttp ? runtime[1] : "") + (t.UsesStore ? runtime[2] : "") + (t.UsesSql ? runtime[3] : "") + (t.UsesImages ? runtime[4] : "") + (t.UsesPictures ? runtime[5] : "") + (t.UsesSigning ? runtime[6] : "") + (t.Served is { } served ? runtime[7].Replace("SANGRE_NEEDS", served.Needs).Replace("SANGRE_SERVED", served.Call) : "") + (terminal ? runtime[9] : "")));
var UiDeps = "    deps: [\n"
    + (terminal ? "        Dep { name: \"tui\", source: .Blood, caps: [.Env], allow_ffi: true }\n        Dep { name: \"ui.tokens\", source: .Blood }\n        Dep { name: \"terminal\", source: .Blood, caps: [.Env], allow_ffi: true }\n"
        : t.IsUi ? "        Dep { name: \"ui\", source: .Blood, allow_ffi: true, allow_callbacks: [\"blood_ui_live_relayout_cb\"] }\n        Dep { name: \"ui.app\", source: .Blood, allow_ffi: true }\n" : "")
    + (t.UsesHttp ? "        Dep { name: \"http\", source: .Blood, caps: [.Clock, .Fs, .Net, .Process, .Random, .Scheduler] }\n" : "")
    + (t.UsesStore ? "        Dep { name: \"kv\", source: .Blood, caps: [.Fs] }\n" : "")
    + (t.UsesSql ? "        Dep { name: \"pg\", source: .Blood, caps: [.Clock, .Fs, .Net, .Random] }\n" : "")
    + (t.UsesSql ? "        Dep { name: \"crypto\", source: .Blood }\n" : "")
    + (t.UsesImages || t.UsesPictures ? "        Dep { name: \"image\", source: .Blood }\n" : "")
    // Blood's web and database clients bring no TLS of their own: the program names the one it uses.
    + (t.UsesSigning || t.UsesHttp || t.UsesSql || t.Served != null ? "        Dep { name: \"tls\", source: .Blood, caps: [.Fs] }\n" : "")
    + "    ]\n"
    + (t.UsesHttp || t.UsesSql ? "    grants: [\n"
        + (t.UsesHttp ? "        Grant { via: [\"http\", \"schedule\"], source: .Blood, caps: [.Clock] }\n" + "        Grant { via: [\"http\", \"tls.io\"], source: .Blood, caps: [.Fs, .Net] }\n" : "")
        + (t.UsesSql ? "        Grant { via: [\"pg\", \"tls.io\"], source: .Blood, caps: [.Fs, .Net] }\n" : "")
        + "    ]\n" : "");
File.WriteAllText(Path.Combine(outDir, "package.blood"), t.IsExe
    ? $"Package {{\n    name: \"{pkg}\"\n    entry: \"{pkg}.main\"\n{(terminal ? "    ffi: Ffi {}\n" : "")}{(t.IsUi || t.UsesHttp || t.UsesStore || t.UsesSql || t.UsesSigning || t.UsesPictures ? UiDeps : "")}}}\n"
    : $"Package {{\n    name: \"{pkg}\"\n    ffi: Ffi {{ symbols: [{string.Join(", ", t.Exports.Select(e => $"\"{e}\""))}] }}\n}}\n");
if (!t.IsExe) File.WriteAllText(Path.Combine(outDir, "Native.g.cs"), t.Bindings.ToString());
if (!t.IsUi && !t.UsesHttp && !t.UsesStore && !t.UsesSql && !t.UsesSigning && !t.UsesPictures) File.Delete(Path.Combine(outDir, "package.lock")); // a window build before this one leaves a lock that no longer fits

var linuxCc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".sangre", "sysroots", "linux-x64", "bin", "x86_64-unknown-linux-gnu-clang");
int Blood(params string[] bloodArgs)
{
    var info = new ProcessStartInfo(blood) { WorkingDirectory = outDir };
    // Linking for Linux wants Linux's own system libraries: tools/linux-sysroot.sh copies them from a Linux machine.
    if (target == "linux-x64" && Environment.GetEnvironmentVariable("BLOOD_CC") == null && File.Exists(linuxCc)) info.Environment["BLOOD_CC"] = linuxCc;
    foreach (var a in bloodArgs) info.ArgumentList.Add(a);
    using var proc = Process.Start(info)!;
    proc.WaitForExit();
    return proc.ExitCode;
}
if ((t.IsUi || t.UsesHttp || t.UsesStore || t.UsesSql || t.UsesSigning || t.UsesPictures) && Blood("pkg", "lock") is var locked and not 0) return locked; // fetches Blood's ui and http packages
var lib = OperatingSystem.IsWindows() ? $"{pkg}.dll" : OperatingSystem.IsMacOS() ? $"lib{pkg}.dylib" : $"lib{pkg}.so";
if (args[0] == "debug")
{
    // Blood writes line tables with --dev --symbols; lldb stops on the Blood line a C# line became and shows the variables.
    if (!t.IsExe) { Console.Error.WriteLine("sangre: debug needs a program with a Main"); return 1; }
    if (breaks.Count == 0) { Console.Error.WriteLine("sangre: say where to stop: sangre debug Hello.cs --break Hello.cs:12"); return 2; }
    var stops = new List<(int Blood, string File, int Line)>();
    foreach (var b in breaks)
    {
        var colon = b.LastIndexOf(':');
        if (colon < 0 || !int.TryParse(b[(colon + 1)..], out var wanted)) { Console.Error.WriteLine($"sangre: '{b}' is not File.cs:line"); return 2; }
        // The line itself, or the next line after it that has a statement, as debuggers do.
        var hit = lineMap.Where(m => Path.GetFileName(m.File) == Path.GetFileName(b[..colon]) && m.Line >= wanted).OrderBy(m => m.Line).ThenBy(m => m.Blood).FirstOrDefault();
        if (hit.File == null) { Console.Error.WriteLine($"sangre: no statement at or after {b}"); return 1; }
        stops.Add(hit);
    }
    if (Blood("build", $"{pkg}.main", "--dev", "--symbols", "-o", pkg) is var built and not 0) return built;
    var lldb = new ProcessStartInfo("lldb") { WorkingDirectory = outDir, RedirectStandardOutput = true, RedirectStandardError = true };
    lldb.ArgumentList.Add("-b");
    foreach (var stop in stops)
    {
        lldb.ArgumentList.Add("-o");
        lldb.ArgumentList.Add($"breakpoint set --file lib.blood --line {stop.Blood} -G true -C 'script print(\"sangre-stop {stop.File}({stop.Line})\")' -C 'frame variable'");
    }
    lldb.ArgumentList.Add("-o");
    lldb.ArgumentList.Add("run");
    lldb.ArgumentList.Add($"./{pkg}");
    using var session = Process.Start(lldb)!;
    session.ErrorDataReceived += (_, e) => { };
    session.BeginErrorReadLine();
    while (session.StandardOutput.ReadLine() is { } line)
    {
        if (line.StartsWith("sangre-stop ")) Console.WriteLine($"-- stopped at {line[12..]}");
        else if (line.StartsWith("(lldb)") || line.StartsWith("Current executable set") || line.StartsWith("Breakpoint ") || line.StartsWith("Process ") && line.Contains("launched")) { }
        else if (line.StartsWith("Process ") && line.Contains("exited")) Console.WriteLine($"-- the program ended{(line.Contains("status = 0 ") ? "" : ": " + line[(line.IndexOf("status"))..])}");
        // `(Shape) shape = (...)`: the Blood type in front says nothing a C# reader needs
        else if (line.StartsWith('(') && line.IndexOf(") ") is var close and > 0 && line.Contains(" = ")) Console.WriteLine("     " + line[(close + 2)..].Replace("sangre_type = ", "class # = "));
        else Console.WriteLine(line);
    }
    session.WaitForExit();
    return 0;
}
if (wasm && (args[0] != "build" || t.IsExe)) { Console.Error.WriteLine("sangre: --wasm builds a library (no Main, public static methods that take and give numbers), with `sangre build`"); return 1; }
if (wasm) lib = pkg + ".wasm";
// Built for size: a page downloads it.
if (target != null && (args[0] != "build" || !t.IsExe || wasm)) { Console.Error.WriteLine("sangre: --target builds a program, with `sangre build`"); return 1; }
if (terminal && (args[0] != "build" || !t.IsUi)) { Console.Error.WriteLine("sangre: --target terminal builds a window program (one that calls App.Run), with `sangre build`"); return 1; }
if (target == "linux-x64" && t.IsUi) { Console.Error.WriteLine("sangre: a window program for Linux is not built yet; --target windows-x64 builds one for Windows"); return 1; }
if (target == "linux-x64" && !File.Exists(linuxCc) && Environment.GetEnvironmentVariable("BLOOD_CC") == null) { Console.Error.WriteLine("sangre: Linux's system libraries are not on this machine yet. Run: tools/linux-sysroot.sh <a Linux x64 machine you reach with ssh>"); return 1; }
var program = target == null ? pkg : $"{pkg}.{target}";   // beside this machine's own program, not over it
// For Windows Blood writes its program as LLVM code; clang turns each piece into Windows code and MinGW-w64 links
// them with Windows' own libraries into one .exe that needs nothing installed. (The way BloodASR builds its app.)
int Windows()
{
    var brewClang = "/opt/homebrew/opt/llvm/bin/clang";
    var clang = File.Exists(brewClang) ? brewClang : "clang";
    var parts = Path.Combine(outDir, "windows-x64");
    if (Directory.Exists(parts)) Directory.Delete(parts, true);
    if (Blood("build", $"{pkg}.main", "--target", "x86_64-pc-windows-msvc", "--emit", "ir", "-o", "windows-x64") is var emitted and not 0) return emitted;
    // Two calls that Blood's runtime expects from its own Windows build.
    File.WriteAllText(Path.Combine(parts, "sangre_windows.c"), "void blood_restore_abnormal_exit(void) {} void blood_restore_abnormal_exit_async(void) {}\n");
    var script = $"set -e; cd '{parts}'; ls *.ll | xargs -P 8 -I{{}} '{clang}' -c --target=x86_64-w64-windows-gnu -O2 -Wno-override-module -ffunction-sections -fdata-sections {{}} -o {{}}.o; "
        + "x86_64-w64-mingw32-gcc -c sangre_windows.c -o sangre_windows.o; "
        // ponytail: Blood 0.0.25's Windows host presses Tab, Space and four more keys when it draws without a screen;
        // they become plain ticks here so `--headless-render` shows the window as it opens. Drop when Blood stops.
        + "f=native/p0000/win/shell_win.c; [ -f $f ] && sed -i '' -E '/case [1-6]: ev.kind = EV_(KEY|TEXT);/s/case ([1-6]):.*/case \\1: ev.kind = EV_TICK; break;/' $f; "
        + "n=0; for c in $(sed -n 's/^native-src: \\([^ ]*\\) .*/\\1/p' MANIFEST.txt); do n=$((n+1)); x86_64-w64-mingw32-gcc -c -O2 -std=c23 -w -DWIN32_LEAN_AND_MEAN -DNOMINMAX -DUNICODE -D_UNICODE -DCOBJMACROS $c -o native$n.o; done; "
        + $"x86_64-w64-mingw32-gcc -static -Wl,--gc-sections -Wl,-s -Wl,--stack,8388608 *.o -o '../{pkg}.exe' {(t.IsUi ? "-ld3d12 -ldxgi -ldwrite -ldcomp -ldwmapi -limm32 -lole32 -loleaut32 -ldxguid -luser32 -lgdi32 -luiautomationcore -lshell32 -lshcore -luuid " : "")}-lntdll -ladvapi32 -lsynchronization -lbcrypt -lws2_32 2>&1 | grep -v drectve || true; test -f '../{pkg}.exe'";
    using var sh = Process.Start(new ProcessStartInfo("sh") { ArgumentList = { "-c", script } })!;
    sh.WaitForExit();
    return sh.ExitCode;
}
if (target == "windows-x64" && Ask("x86_64-w64-mingw32-gcc", "--version") == null) { Console.Error.WriteLine("sangre: a program for Windows needs MinGW-w64 and LLVM's clang. Run: brew install mingw-w64 llvm"); return 1; }
if (target == "windows-x64") program = pkg + ".exe";
// `--target web`: the same window in a browser. Blood's ui.web package draws it there; its host scripts and the
// shader are copied beside the program, with a page that shows it. Everything goes to <outdir>/web.
int Web()
{
    if (!t.IsUi) { Console.Error.WriteLine("sangre: --target web builds a window program (one that calls App.Run)"); return 1; }
    // ponytail: only a window that keeps everything in its own state. Blood's browser host lets the program ask
    // nothing of the page, so files, Http, the store and pictures wait for a bridge through the page.
    var whyNot = t.WebWhyNot != "" ? t.WebWhyNot : t.UsesSql ? "it asks a database" : t.UsesSigning ? "it signs" : t.UsesPictures ? "it works on pictures" : t.Served != null ? "it is a server" : "";
    if (whyNot != "") { Console.Error.WriteLine($"sangre: --target web builds a window that keeps everything in its own state; this one is not built for the browser yet because {whyNot}"); return 1; }
    var stage = Path.Combine(outDir, "web-parts");
    var site = Path.Combine(outDir, "web");
    Directory.CreateDirectory(stage); Directory.CreateDirectory(site);
    var source = File.ReadAllText(Path.Combine(outDir, "lib.blood"));
    // The window's own loop and Main stay out; sangre_first, written after them, stays in.
    int cut = source.IndexOf("priv fn sangre_window("), first = source.IndexOf("priv fn sangre_first(");
    // In the page there is no machine to ask: the one outside service is the page, which gives settings and asks servers.
    const string machine = "std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns";
    var own = (source[..cut] + source[first..]).Replace(machine, "SangrePage").Replace("std.sys." + "Env.var(", "sangre_page_env(");
    var asks = own.Contains("SangrePage");
    foreach (var gone in new[] { "std.sys.Fs", "std.sys.Process", "std.sys.Stdio", "std.sys.Env", "std.sys.Clock" })
        if (own.Contains(gone + ".")) { Console.Error.WriteLine($"sangre: this window is not built for the browser yet because it uses {gone.Replace("std.sys.Fs", "files or folders").Replace("std.sys.Process", "other programs").Replace("std.sys.Stdio", "the console").Replace("std.sys.Env", "the whole environment").Replace("std.sys.Clock", "the clock")}; in a page it can ask a server (Http) and read a setting (Environment.GetEnvironmentVariable)"); return 1; }
    File.WriteAllText(Path.Combine(stage, "lib.blood"), own);
    File.WriteAllText(Path.Combine(stage, "sangre_rt.blood"), $"namespace {pkg}\n\n" + (asks ? runtime[0].Replace("priv fn sangre_random_hex(", "priv fn sangre_random_hex_machine(") + runtime[8] : runtime[0]));
    var needs = asks ? " needs { SangrePage }" : "";
    // A starting state that cannot fail needs no catch, and Blood refuses one.
    var starts = own.Contains("fn sangre_first() -> " + t.WebState + " {") || own.Contains("fn sangre_first() -> " + t.WebState + " needs { SangrePage } {");
    // What the page calls: open, close, one step for each event or frame, an edit of a text field, and a read of
    // each part of the frame. The shape is Blood's own (tools/ui-preview/frame.blood).
    var frame = new StringBuilder($"namespace {pkg}\n\nstruct SangreWeb {{\n    model: {t.WebState}\n    surface: ui.web.Surface<SangreMsg>\n}}\n\n"
        + $"priv fn sangre_web_on(mut s: {t.WebState}, move msg: SangreMsg, move cmds: ui.Cmds<SangreMsg>) -> ui.Cmds<SangreMsg>{needs} {{\n    let sink = move cmds\n    sangre_on(mut s, move msg, mut sink)\n    return move sink\n}}\n\n"
        + $"@export(\"open_surface\")\npub fn open_surface(width: f32, height: f32, reduced: bool) -> u64{needs} {{\n    {(starts ? "" : "try {\n    ")}    return std.hot.box_new<SangreWeb>(SangreWeb {{\n            model: sangre_first(){(starts ? "" : "?")}\n            surface: ui.web.Surface.open<SangreMsg>(width, height, reduced)\n        }})\n{(starts ? "" : "    } catch { _ => { return 0u64 } }\n")}}}\n\n"
        + "@export(\"close_surface\")\npub fn close_surface(handle: u64) -> bool {\n    std.hot.try_box_drop<SangreWeb>(handle)\n}\n\n"
        + $"@export(\"step_surface\")\npub fn step_surface(handle: u64, now_ns: u64, kind: u32, mods: u32, a: i32, b: i32, mut header: [u32]) -> u32{needs} {{\n    let .Some(s) = std.hot.try_box_take<SangreWeb>(handle) else {{ return 0u32 }}\n    defer {{ std.hot.box_put<SangreWeb>(handle, move s) }}\n    let h = s.surface.step_with(mut s.model, now_ns, kind, mods, a, b, sangre_draw, sangre_web_on)\n    ui.web.write_header(h, mut header)\n}}\n\n"
        + $"@export(\"edit_surface\")\npub fn edit_surface(handle: u64, id: u64, time_ns: u64, basis: u64, command: u32, anchor: u32, caret: u32, data: [u8]) -> bool{needs} {{\n    let .Some(s) = std.hot.try_box_take<SangreWeb>(handle) else {{ return false }}\n    defer {{ std.hot.box_put<SangreWeb>(handle, move s) }}\n    s.surface.edit_with(mut s.model, id, time_ns, basis, command, anchor, caret, data, sangre_draw, sangre_web_on)\n}}\n");
    foreach (var (part, of) in new[] { ("text", "u8"), ("quads", "ui.engine.QuadInst"), ("tris", "ui.engine.TriInst"), ("icons", "ui.engine.IconRun"), ("runs", "ui.engine.TextRun"), ("glyphs", "ui.engine.GlyphInst"), ("strokes", "ui.engine.StrokeInst"), ("images", "ui.engine.ImageInst"), ("clips", "ui.engine.ClipRect"), ("controls", "ui.engine.A11yNode"), ("names", "u8"), ("surfaces", "ui.web.SurfaceWire") })
        frame.Append($"\n@export(\"read_surface_{part}\")\npub fn read_surface_{part}(handle: u64, mut out: [{of}]) -> u32 {{\n    let .Some(s) = std.hot.try_box_take<SangreWeb>(handle) else {{ return 0u32 }}\n    defer {{ std.hot.box_put<SangreWeb>(handle, move s) }}\n    let len = out.len()\n    s.surface.copy_{part}(mut out[0u64..len])\n}}\n");
    File.WriteAllText(Path.Combine(stage, "frame.blood"), frame.ToString());
    File.WriteAllText(Path.Combine(stage, "package.blood"), $"Package {{\n    name: \"{pkg}\"\n    deps: [\n        Dep {{ name: \"ui\", source: .Blood, allow_ffi: true, allow_callbacks: [\"blood_ui_live_relayout_cb\"] }}\n        Dep {{ name: \"ui.web\", source: .Blood, allow_ffi: true }}\n    ]\n    ffi: Ffi {{ symbols: [\"open_surface\", \"close_surface\", \"step_surface\", \"edit_surface\", \"read_surface_*\"{(asks ? ", \"sangre_page_*\"" : "")}]{(asks ? ", common: Link { ld_flags: [\"--allow-undefined\"] }" : "")} }}\n}}\n");
    int In(params string[] bloodArgs)
    {
        var info = new ProcessStartInfo(blood) { WorkingDirectory = stage };
        foreach (var a in bloodArgs) info.ArgumentList.Add(a);
        using var proc = Process.Start(info)!;
        proc.WaitForExit();
        return proc.ExitCode;
    }
    if (In("pkg", "lock") is var lockedWeb and not 0) return lockedWeb;
    if (In("build", pkg, "--emit", "cdylib", "--target", "wasm32-unknown-unknown", "-o", "surface.wasm") is var built and not 0)
    {
        if (asks) Console.Error.WriteLine("sangre: in a browser a window can ask a server (Http) and read a setting (Environment.GetEnvironmentVariable); files, folders, other programs and the console are not there");
        return built;
    }
    // Blood's packages are kept by their hash; the lock file says which.
    string Kept(string name)
    {
        var lockText = File.ReadAllText(Path.Combine(stage, "package.lock"));
        var at = lockText.IndexOf($"name: \"{name}\"");
        var hash = at < 0 ? "" : lockText[lockText.IndexOf("blake3:", at)..].Split('"')[0]["blake3:".Length..];
        var cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME") is { Length: > 0 } x ? x : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
        return Path.Combine(cache, "blood", "v1", "pkgs", hash);
    }
    var scripts = Path.Combine(Kept("ui.web"), "js");
    var shader = Path.Combine(Kept("ui"), "linux", "shaders.wgsl.inc");
    if (!File.Exists(Path.Combine(scripts, "host.js")) || !File.Exists(shader)) { Console.Error.WriteLine($"sangre: Blood's browser scripts were not found in {scripts}"); return 1; }
    // Blood keeps its packages read-only; the copies are ordinary files, so the next build can replace them.
    void Take(string from, string name)
    {
        var to = Path.Combine(site, name);
        File.Delete(to);
        File.Copy(from, to);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(to, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
    }
    foreach (var script in new[] { "abi.js", "trap.js", "host.js", "window.js", "render.js", "editor.js" }) Take(Path.Combine(scripts, script), script);
    // Blood measures text in the browser by an average letter width, then cuts each label to that width: a bold
    // word with wide letters loses its end. Until Blood measures with the page's font, a label that starts at the
    // left is given the room the browser says it needs.
    // ponytail: one line of Blood's render.js changed on the way; what is placed after such a label can overlap it.
    var paint = Path.Combine(site, "render.js");
    var painted = File.ReadAllText(paint);
    const string cutTo = "ink.rect(x, y, w, h)";
    if (painted.Split(cutTo).Length == 2) File.WriteAllText(paint, painted.Replace(cutTo, "ink.font = (FACES[face] ?? FACES[0]).replace('{s}', String(size)); ink.rect(x, y, align === 0 ? Math.max(w, ink.measureText(text).width + 1) : w, h)"));
    else Console.Error.WriteLine("sangre: Blood's render.js is not the one this was written for; labels may be cut at their right end");
    Take(shader, "ui.wgsl");
    // Blood's loader takes a program that asks nothing. Ours may ask the page (sangre/page.js), and nothing else.
    var loader = Path.Combine(site, "window.js");
    var loading = File.ReadAllText(loader);
    const string alone = "const { module, instance: { exports: e } } = await WebAssembly.instantiate(bytes, {})\n  if (WebAssembly.Module.imports(module).length) throw Error('Unexpected imports')";
    if (loading.Split(alone).Length == 2) File.WriteAllText(loader, loading.Replace(alone, "let e\n  const module = await WebAssembly.compile(bytes)\n  const env = globalThis.sangrePage(() => e.memory)\n  // Letting the page's functions in also lets in the ones Blood's ui keeps for a real window; none is called here.\n  for (const i of WebAssembly.Module.imports(module)) {\n    if (i.module !== 'env' || !/^(sangre_page_|blood_ui_)/.test(i.name)) throw Error('Unexpected imports')\n    env[i.name] ??= () => { throw Error(i.name + ' is not there in a browser') }\n  }\n  e = (await WebAssembly.instantiate(module, { env })).exports"));
    else if (asks) { Console.Error.WriteLine("sangre: Blood's window.js is not the one this was written for; the program cannot ask the page"); return 1; }
    File.Copy(Path.Combine(AppContext.BaseDirectory, "page.js"), Path.Combine(site, "page.js"), true);
    File.Copy(Path.Combine(stage, "surface.wasm"), Path.Combine(site, "surface.wasm"), true);
    File.WriteAllText(Path.Combine(site, "index.html"), File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "web.html")).Replace("SANGRE_TITLE", System.Net.WebUtility.HtmlEncode(t.WebTitle)));
    Console.WriteLine($"sangre: {args[1]} -> {site}/ (serve that folder and open it in a browser)");
    return 0;
}
if (target == "web") return Web();
var code = target == "windows-x64" ? Windows() : t.IsExe && target != null ? Blood("build", $"{pkg}.main", "--target", target, "-o", program) : t.IsExe ? Blood("build", $"{pkg}.main", "-o", pkg) : wasm ? Blood("build", pkg, "--emit", "cdylib", "--target", "wasm32-unknown-unknown", "--opt", "z", "--lto", "full", "-o", lib) : Blood("build", pkg, "--emit", "cdylib", "-o", lib);
if (testing && code == 0)
{
    using var run = Process.Start(new ProcessStartInfo(Path.GetFullPath(Path.Combine(outDir, pkg))))!;
    run.WaitForExit();
    return run.ExitCode;
}
if (code == 0 && args[0] == "app")
{
    // A macOS app is a folder: Info.plist, and in MacOS/ a launcher next to the program. Finder starts apps with a bare
    // PATH and in "/", so the launcher adds where dotnet, blood and sangre live and moves to the folder asked for.
    if (!t.IsUi || !OperatingSystem.IsMacOS()) { Console.Error.WriteLine("sangre: app needs a window program, on macOS"); return 1; }
    appName ??= pkg;
    var bundle = Path.Combine(outDir, appName + ".app");
    var macos = Path.Combine(bundle, "Contents", "MacOS");
    if (Directory.Exists(bundle)) Directory.Delete(bundle, true);
    Directory.CreateDirectory(macos);
    File.Copy(Path.Combine(outDir, pkg), Path.Combine(macos, pkg + "-bin"));
    var move = appFolder != null ? $"mkdir -p \"$HOME/{appFolder}\" && cd \"$HOME/{appFolder}\"\n" : "";
    File.WriteAllText(Path.Combine(macos, pkg), $"#!/bin/sh\nexport PATH=\"$HOME/.dotnet/tools:$HOME/.blood/bin:/opt/homebrew/bin:/usr/local/share/dotnet:/usr/local/bin:$PATH\"\n[ -d /opt/homebrew/share/dotnet ] && export DOTNET_ROOT=/opt/homebrew/share/dotnet\n{move}exec \"$(dirname \"$0\")/{pkg}-bin\" \"$@\"\n");
    File.SetUnixFileMode(Path.Combine(macos, pkg), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
    File.WriteAllText(Path.Combine(bundle, "Contents", "Info.plist"), $"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\"><dict>\n<key>CFBundleName</key><string>{appName}</string>\n<key>CFBundleDisplayName</key><string>{appName}</string>\n<key>CFBundleIdentifier</key><string>sangre.{pkg}</string>\n<key>CFBundleExecutable</key><string>{pkg}</string>\n<key>CFBundlePackageType</key><string>APPL</string>\n<key>CFBundleShortVersionString</key><string>1.0</string>\n<key>NSHighResolutionCapable</key><true/>\n</dict></plist>\n");
    Console.WriteLine($"sangre: {args[1]} -> {bundle}");
    return 0;
}
// Blood puts its memory allocator and error reports in every library and offers them to the page. Binaryen, when
// it is installed, removes what the public methods never reach, then makes the rest as small as it can.
if (code == 0 && wasm && Ask("wasm-opt", "--version") != null)
{
    var full = Path.Combine(outDir, lib);
    var before = new FileInfo(full).Length;
    File.WriteAllText(Path.Combine(outDir, "keep.json"), "[{\"name\":\"page\",\"root\":true,\"reaches\":[" + string.Join(",", t.Exports.Append("memory").Select(e => $"\"{e}\"")) + "]},"
        + string.Join(",", t.Exports.Append("memory").Select(e => $"{{\"name\":\"{e}\",\"export\":\"{e}\"}}")) + "]");
    Ask("wasm-metadce", "--all-features", full, "-f", Path.Combine(outDir, "keep.json"), "-o", full + ".kept");
    if (File.Exists(full + ".kept"))
    {
        Ask("wasm-opt", "--all-features", "-Oz", "--converge", "--strip-debug", "--strip-producers", "--strip-target-features", full + ".kept", "-o", full);
        File.Delete(full + ".kept");
        Console.WriteLine($"sangre: {lib} is {new FileInfo(full).Length} bytes ({before} before Binaryen took out what the page cannot reach)");
    }
}
if (code == 0) Console.WriteLine($"sangre: {args[1]} -> {Path.Combine(outDir, t.IsExe ? program : lib)}");
return code;

// First line of what a tool prints, or null when it is not there.
static string? Ask(string tool, params string[] toolArgs)
{
    try
    {
        var info = new ProcessStartInfo(tool) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in toolArgs) info.ArgumentList.Add(a);
        using var proc = Process.Start(info)!;
        var text = proc.StandardOutput.ReadToEnd() + proc.StandardError.ReadToEnd();
        proc.WaitForExit();
        return proc.ExitCode == 0 ? text.Split('\n')[0].Trim() : null;
    }
    catch (Exception) { return null; }
}

int Doctor()
{
    var missing = 0;
    void Row(string what, string? found, string fix, bool needed = true)
    {
        Console.WriteLine(found != null ? $"  ok       {what}: {found}" : $"  {(needed ? "MISSING" : "optional")}  {what}: {fix}");
        if (found == null && needed) missing++;
    }
    Console.WriteLine("sangre doctor");
    Row(".NET", Environment.Version.ToString(), "");
    Row("Blood compiler", Ask(blood, "-V"), "install it from https://github.com/anomalyco/blood");
    Row("C compiler (Blood links with it)", Ask("cc", "--version"), OperatingSystem.IsMacOS() ? "run: xcode-select --install" : "install Clang 16 or newer");
    if (OperatingSystem.IsMacOS()) Row("Xcode Command Line Tools (windows need 16.3 or newer)", Ask("pkgutil", "--pkg-info=com.apple.pkg.CLTools_Executables") is { } p ? Ask("sh", "-c", "pkgutil --pkg-info=com.apple.pkg.CLTools_Executables | grep version") ?? p : null, "run: xcode-select --install");
    Row("Binaryen (makes `sangre build --wasm` much smaller)", Ask("wasm-opt", "--version"), "run: brew install binaryen", needed: false);
    Row("Linux system libraries (only for `sangre build --target linux-x64`)", File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".sangre", "sysroots", "linux-x64", "bin", "x86_64-unknown-linux-gnu-clang")) ? "copied" : null, "run: tools/linux-sysroot.sh <a Linux x64 machine you reach with ssh>", needed: false);
    Row("MinGW-w64 (only for `sangre build --target windows-x64`)", Ask("x86_64-w64-mingw32-gcc", "--version"), "run: brew install mingw-w64 llvm", needed: false);
    Row("wasm-ld (only for `sangre build --wasm`)", Ask("wasm-ld", "--version"), "run: brew install lld", needed: false);
    Console.WriteLine(missing == 0 ? "Everything Sangre needs is here." : $"{missing} missing.");
    return missing == 0 ? 0 : 1;
}

// The same files `dotnet new sangre-<kind>` writes: one source, in templates/.
int New(string kind, string name)
{
    if (Directory.Exists(name) || File.Exists(name)) { Console.Error.WriteLine($"sangre: {name} exists already"); return 1; }
    var from = Path.Combine(AppContext.BaseDirectory, "templates", kind);
    Directory.CreateDirectory(name);
    foreach (var file in Directory.GetFiles(from))
        File.WriteAllText(Path.Combine(name, Path.GetFileName(file).Replace("SangreApp", name)), File.ReadAllText(file).Replace("SangreApp", name));
    if (kind == "window") File.Copy(Path.Combine(AppContext.BaseDirectory, "Sangre.UI.cs"), Path.Combine(name, "Sangre.UI.cs"));
    Console.WriteLine($"sangre: wrote {name}/. Next: cd {name} && dotnet build");
    return 0;
}

// One object got a second reference: its class has to live on the heap (see Translator.SharedNames).
// Http.Local(prefix, Handler) answers requests inside the program. It is done in C#, before translation: every
// Http call goes through a method written into the class that called Http.Local, which asks the handler when the
// address starts with the prefix and the network otherwise. So a handler is translated like any other method.
// Nothing here adds a line break, so the line numbers in messages stay those of the file.
// Objects that save themselves: `class Customer : Persistent` and a `Session`. .NET finds a class's fields while the
// program runs; Blood cannot, so here the Session is written out in C# for the classes of this program, before the
// translation: `session.Save(customer)` becomes a call to `SaveCustomer`, a method that names every field.
static class Persist
{
    public static List<SyntaxTree> Apply(List<SyntaxTree> trees)
    {
        if (!trees.Any(t => t.GetRoot().DescendantNodes().OfType<SimpleBaseTypeSyntax>().Any(b => b.Type.ToString() is "Persistent" or "Sangre.Persistent"))) return trees;
        var comp = CSharpCompilation.Create("persist", [.. trees, CSharpSyntaxTree.ParseText("global using System;"),
            CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sangre.UI.cs")), path: "Sangre.UI.cs")],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)));
        var classes = new List<INamedTypeSymbol>();
        var changes = new Dictionary<SyntaxNode, SyntaxNode>();
        foreach (var tree in trees)
        {
            var model = comp.GetSemanticModel(tree);
            foreach (var c in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                if (model.GetDeclaredSymbol(c) is { BaseType: { Name: "Persistent", ContainingNamespace.Name: "Sangre" } } symbol)
                {
                    classes.Add(symbol);
                    // The class keeps its Id as a field of its own and no longer has a base class.
                    var bases = c.BaseList!.Types.Where(b => b.Type.ToString() is not ("Persistent" or "Sangre.Persistent")).ToList();
                    changes[c] = c.WithBaseList(bases.Count == 0 ? null : c.BaseList.WithTypes(SyntaxFactory.SeparatedList(bases)))
                        .WithIdentifier(c.Identifier.WithTrailingTrivia(SyntaxFactory.Space))
                        .WithMembers(c.Members.Insert(0, SyntaxFactory.ParseMemberDeclaration("public long Id;\n")!));
                }
            // Calls first, so a call inside a persistent class is not lost when the class itself is replaced.
            foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
                if (model.GetSymbolInfo(call).Symbol is IMethodSymbol { ContainingType: { Name: "Session", ContainingNamespace.Name: "Sangre" }, TypeArguments: [var type] } method
                    && call.Expression is MemberAccessExpressionSyntax { Name: var name })
                {
                    if (name.Ancestors().OfType<ClassDeclarationSyntax>().Any(changes.ContainsKey)) throw new Unsupported(call, "a Session used inside a Persistent class");
                    changes[name] = SyntaxFactory.IdentifierName(method.Name + type.Name);
                }
        }
        var body = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing Sangre;\n\nsealed class Session\n{\n    string at;\n    public Session(string address) { at = address; }\n    string Where(string criteria) => criteria == \"\" ? \"\" : \"?where=\" + (at.StartsWith(\"http\") ? Http.Escape(criteria) : criteria);\n");
        foreach (var c in classes)
        {
            var (n, place) = (c.Name, c.Name.ToLowerInvariant());
            var fields = c.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic && !f.IsImplicitlyDeclared).ToList();
            string Fail(IFieldSymbol f) => throw new Unsupported(f.DeclaringSyntaxReferences[0].GetSyntax(), $"a field of type {f.Type} in a Persistent class (text, int, long, double and bool are saved)");
            var write = string.Join(",", fields.Select(f => $"\\\"{f.Name}\\\":" + (f.Type.SpecialType switch
            {
                SpecialType.System_String => $"{{Json.Quote(o.{f.Name})}}",
                SpecialType.System_Boolean => $"{{(o.{f.Name} ? \"true\" : \"false\")}}",
                SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Double => $"{{o.{f.Name}}}",
                _ => Fail(f),
            })));
            var read = string.Concat(fields.Select(f => $" o.{f.Name} = " + (f.Type.SpecialType switch
            {
                SpecialType.System_String => $"Json.Text(doc, \"{f.Name}\")",
                SpecialType.System_Boolean => $"Json.Raw(doc, \"{f.Name}\") == \"true\"",
                SpecialType.System_Double => $"Json.Number(doc, \"{f.Name}\")",
                _ => $"({f.Type})Json.Number(doc, \"{f.Name}\")",
            }) + ";"));
            body.Append($$"""
                    public void Save{{n}}({{n}} o)
                    {
                        var json = $"{{"{{"}}{{write}}{{"}}"}}";
                        if (o.Id == 0) o.Id = (long)Json.Number(Http.Post(at + "/{{place}}", json), "id");
                        else Http.Send("PUT", $"{at}/{{place}}/{o.Id}", new string[0], json);
                    }
                    public void Delete{{n}}({{n}} o) { Http.Send("DELETE", $"{at}/{{place}}/{o.Id}", new string[0], ""); o.Id = 0; }
                    static {{n}} Read{{n}}(string doc) { var o = new {{n}}(); o.Id = (long)Json.Number(doc, "id");{{read}} return o; }
                    public {{n}}? Find{{n}}(long id) { var doc = Http.Get($"{at}/{{place}}/{id}"); if (doc == "") return null; return Read{{n}}(doc); }
                    public List<{{n}}> Query{{n}}(string criteria)
                    {
                        var docs = Http.Get(at + "/{{place}}" + Where(criteria));
                        var found = new List<{{n}}>();
                        for (var i = 0; i < Json.Count(docs, ""); i++) found.Add(Read{{n}}(Json.Raw(docs, i.ToString())));
                        return found;
                    }

                """);
        }
        body.Append("}\n");
        var result = trees.Select(t => CSharpSyntaxTree.ParseText(t.GetRoot().ReplaceNodes(changes.Keys.Where(k => k.SyntaxTree == t), (old, _) => changes[old]).ToFullString(), Parse.Options, path: t.FilePath)).ToList();
        result.Add(CSharpSyntaxTree.ParseText("#nullable enable\n" + body, path: "Session.g.cs"));
        return result;
    }
}

sealed class LocalHttp(string owner, bool local, bool checks, bool wants) : CSharpSyntaxRewriter
{
    static bool IsHttp(InvocationExpressionSyntax inv, out string name)
    {
        name = inv.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "Http" } } m ? m.Name.Identifier.Text : "";
        return name is "Get" or "Post" or "Send" or "Ask" or "Local" or "Serve" or "ServeAll" or "ServeMany" or "ServeManyAll" or "ServeTogether" or "ServeTogetherAll";
    }

    public static List<SyntaxTree> Apply(List<SyntaxTree> trees)
    {
        var locals = trees.SelectMany(t => t.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()).Where(i => IsHttp(i, out var n) && n == "Local" && i.ArgumentList.Arguments.Count == 2).ToList();
        // Http.Serve(port, Handler, token): the handler becomes a method with a fixed name, which the server calls.
        var serves = trees.SelectMany(t => t.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()).Where(i => IsHttp(i, out var n) && n is "Serve" or "ServeAll" or "ServeMany" or "ServeManyAll" or "ServeTogether" or "ServeTogetherAll" && i.ArgumentList.Arguments.Count >= 2).ToList();
        if (locals.Count == 0 && serves.Count == 0) return trees;
        // Several Http.Serve lines are fine when they name the same method: the program picks one as it runs.
        if (serves.FirstOrDefault(x => x.ArgumentList.Arguments[1].ToString() != serves[0].ArgumentList.Arguments[1].ToString()) is { } other) throw new Unsupported(other, "a second Http.Serve with another method in one program");
        if ((locals.Count > 0 ? locals[0] : serves[0]).Ancestors().OfType<ClassDeclarationSyntax>().FirstOrDefault() is not { } home) return trees;
        var owner = home.Identifier.Text;
        var asks = string.Concat(locals.Select(l => $"if (url.StartsWith({l.ArgumentList.Arguments[0]})) {{ var sangreLocal = {l.ArgumentList.Arguments[1]}(method, url, body); return (sangreLocal == \"\" ? 404 : 200, sangreLocal); }} "));
        var sends = string.Concat(locals.Select(l => $"if (url.StartsWith({l.ArgumentList.Arguments[0]})) return {l.ArgumentList.Arguments[1]}(method, url, body); "));
        var added = new List<string>();
        if (locals.Count > 0)
        {
            added.Add($" internal static (int, string) SangreAsk(string method, string url, string[] headers, string body) {{ {asks}return Sangre.Http.Ask(method, url, headers, body); }}");
            added.Add($" internal static string SangreSend(string method, string url, string[] headers, string body) {{ {sends}return Sangre.Http.Send(method, url, headers, body); }} ");
        }
        // A method with four parameters also gets the token the request carried, and decides itself who may do what.
        var checks = false; var wants = false;
        if (serves.Count > 0)
        {
            var handler = serves[0].ArgumentList.Arguments[1].ToString();
            var named = handler.Substring(handler.LastIndexOf('.') + 1);
            // Four parameters: the method also gets the token. Five: the token and the headers it asked for, as JSON.
            var count = handler == "Store.Answer" ? 3 : trees.SelectMany(t => t.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()).Where(d => d.Identifier.Text == named).Select(d => d.ParameterList.Parameters.Count).FirstOrDefault();
            checks = count >= 4; wants = count == 5;
            added.Add($" internal static string SangreServed(string method, string url, string token, string headers, string body) {{ return {handler}(method, url, {(checks ? "token, " : "")}{(count == 5 ? "headers, " : "")}body); }} ");
        }
        var local = locals.Count > 0;
        return trees.Select(t =>
        {
            var root = new LocalHttp(owner, local, checks, wants).Visit(t.GetRoot());
            if (t == home.SyntaxTree)
            {
                var now = root.DescendantNodes().OfType<ClassDeclarationSyntax>().First(c => c.Identifier.Text == owner);
                root = root.ReplaceNode(now, now.AddMembers(added.Select(a => SyntaxFactory.ParseMemberDeclaration(a)!).ToArray()));
            }
            return CSharpSyntaxTree.ParseText(root.ToFullString(), Parse.Options, path: t.FilePath);
        }).ToList();
    }

    public override SyntaxNode? VisitExpressionStatement(ExpressionStatementSyntax node) =>
        node.Expression is InvocationExpressionSyntax inv && IsHttp(inv, out var n) && n == "Local"
            ? SyntaxFactory.ParseStatement("{ }").WithTriviaFrom(node)   // the registration is now the method above
            : base.VisitExpressionStatement(node);

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        var inv = (InvocationExpressionSyntax)base.VisitInvocationExpression(node)!;
        if (!IsHttp(inv, out var n) || n == "Local") return inv;
        var a = inv.ArgumentList.Arguments.Select(x => x.ToString()).ToList();
        if (n is "Serve" or "ServeAll" or "ServeMany" or "ServeManyAll" or "ServeTogether" or "ServeTogetherAll") return a.Count < 2 ? inv : SyntaxFactory.ParseExpression($"Sangre.Http.SangreServe({a[0]}, {(a.Count > 2 && !wants ? a[2] : "\"\"")}, {(n.EndsWith("All") ? "true" : "false")}, {(checks ? "true" : "false")}, {(n.StartsWith("ServeMany") ? "1" : n.StartsWith("ServeTogether") ? "2" : "0")}, {(a.Count > 2 && wants ? a[2] : "new string[0]")})").WithTriviaFrom(inv);
        if (!local) return inv;
        var call = n switch
        {
            "Get" when a.Count == 1 => $"{owner}.SangreSend(\"GET\", {a[0]}, new string[0], \"\")",
            "Post" when a.Count == 2 => $"{owner}.SangreSend(\"POST\", {a[0]}, new string[0], {a[1]})",
            "Send" when a.Count == 4 => $"{owner}.SangreSend({string.Join(", ", a)})",
            "Ask" when a.Count == 4 => $"{owner}.SangreAsk({string.Join(", ", a)})",
            _ => null,
        };
        return call == null ? inv : SyntaxFactory.ParseExpression(call).WithTriviaFrom(inv);
    }
}

class NeedsSharing(SyntaxNode at, string what, string typeName) : Unsupported(at, what)
{
    public string TypeName => typeName;
}

class Unsupported(SyntaxNode at, string what)
    : Exception($"{at.GetLocation().GetLineSpan().Path}({at.GetLocation().GetLineSpan().StartLinePosition.Line + 1}): sangre does not support {what} yet");

// The semantic model of whichever source file a node is in, so the translator can ask about any node.
class Models(CSharpCompilation comp, List<SyntaxTree> trees)
{
    readonly Dictionary<SyntaxTree, SemanticModel> models = trees.ToDictionary(t => t, t => comp.GetSemanticModel(t));
    public IEnumerable<SyntaxNode> Nodes => trees.SelectMany(t => t.GetRoot().DescendantNodes());
    public string Files => string.Join(", ", trees.Select(t => Path.GetFileName(t.FilePath)));
    public bool Has(SyntaxTree t) => models.ContainsKey(t);
    public INamedTypeSymbol? Type(string fullName) => comp.GetTypeByMetadataName(fullName);
    public SemanticModel SemanticFor(SyntaxNode n) => models[n.SyntaxTree];
    public SymbolInfo GetSymbolInfo(SyntaxNode n) => models[n.SyntaxTree].GetSymbolInfo(n);
    // Inside a generic class the translator reads T as the type it is being written for.
    public Func<ITypeSymbol?, ITypeSymbol?> Real = t => t;
    public readonly record struct Typed(ITypeSymbol? Type, ITypeSymbol? ConvertedType);
    public Typed GetTypeInfo(SyntaxNode n) { var i = models[n.SyntaxTree].GetTypeInfo(n); return new(Real(i.Type), Real(i.ConvertedType)); }
    public ITypeSymbol Array(ITypeSymbol element) => comp.CreateArrayTypeSymbol(element);
    public Optional<object?> GetConstantValue(SyntaxNode n) => models[n.SyntaxTree].GetConstantValue(n);
    public ISymbol? GetDeclaredSymbol(SyntaxNode n) => models[n.SyntaxTree].GetDeclaredSymbol(n);
    public IMethodSymbol? GetDeclaredSymbol(BaseMethodDeclarationSyntax n) => models[n.SyntaxTree].GetDeclaredSymbol(n);
    public INamedTypeSymbol? GetDeclaredSymbol(BaseTypeDeclarationSyntax n) => models[n.SyntaxTree].GetDeclaredSymbol(n);
    public DataFlowAnalysis? AnalyzeDataFlow(SyntaxNode n) => n is StatementSyntax st ? models[n.SyntaxTree].AnalyzeDataFlow(st) : models[n.SyntaxTree].AnalyzeDataFlow((ExpressionSyntax)n);
}

// Box<int>.Get and Box<T>.Get are the same method to the analysis.
// Looks a type up as it is in the generic class being written: ListStack<T> is ListStack<int> while T is int.
sealed class AsReal(Func<ITypeSymbol?, ITypeSymbol?> real) : IEqualityComparer<ISymbol>
{
    public bool Equals(ISymbol? a, ISymbol? b) => SymbolEqualityComparer.Default.Equals(a is ITypeSymbol x ? real(x) : a, b is ITypeSymbol y ? real(y) : b);
    public int GetHashCode(ISymbol s) => SymbolEqualityComparer.Default.GetHashCode(s is ITypeSymbol t ? real(t) : s);
}

sealed class ByDefinition : IEqualityComparer<ISymbol>
{
    public static readonly ByDefinition It = new();
    public bool Equals(ISymbol? a, ISymbol? b) => SymbolEqualityComparer.Default.Equals(a?.OriginalDefinition, b?.OriginalDefinition);
    public int GetHashCode(ISymbol s) => SymbolEqualityComparer.Default.GetHashCode(s.OriginalDefinition);
}

class Translator(Models model, string pkg)
{
    // ---- Shared objects. A class whose objects get a second reference (one object in two lists, in a list and a
    // field, under two names) cannot be a Blood value, which has one owner. Its objects live in a heap instead, one
    // Vec per class in SangreHeap, and the C# reference is the index. The heap is handed to every function that
    // touches such an object. Sangre finds these classes by itself: the first second reference stops the
    // translation, and it starts again with that class shared.
    // ponytail: nothing is ever taken out of the heap; add a free list or a collector when a program runs long enough to care.
    public HashSet<string> SharedNames = [];
    bool IsShared(ITypeSymbol? t) => SharedNames.Count > 0 && t != null && Bare(t) is var b && IsObj(b)
        && (Open(Real(b)) ? SharedNames.Any(n => n.StartsWith(b.Name + "_")) // Cell<T> seen from outside any one use of it
            : SharedNames.Contains(TypeName(b)));
    bool structThis; // inside a constructor `this` is still the plain struct being filled in
    ITypeSymbol? thisType;
    string ThisDot => !structThis && IsShared(thisType) ? $"sangre_heap.{TypeName(thisType!)}[this]." : "this.";
    // The object an expression means, as a place: the heap slot for a shared class.
    string Obj(ExpressionSyntax e)
    {
        var t = model.GetTypeInfo(e).Type;
        if (!IsShared(t) || structThis && Unparen(e) is ThisExpressionSyntax) return Atom(Expr(e));
        return $"sangre_heap.{TypeName(Bare(t!))}[{Expr(e)}]";
    }
    Unsupported Share(SyntaxNode at, ITypeSymbol? t, string what)
    {
        if (t == null || !IsObj(Bare(t)) || IsShared(t)) return new Unsupported(at, what);
        var type = (INamedTypeSymbol)Bare(t);
        return new NeedsSharing(at, what, TypeName(type));
    }
    // Does this method, constructor or computed property touch the heap, itself or through what it calls?
    HashSet<ISymbol>? heapy;
    bool Heapy(ISymbol? member)
    {
        if (SharedNames.Count == 0 || member == null) return false;
        if (heapy == null)
        {
            heapy = new(ByDefinition.It);
            var code = model.Nodes.Where(n => n is BaseMethodDeclarationSyntax || n is PropertyDeclarationSyntax { ExpressionBody: not null }).ToList();
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var m in code)
                {
                    var me = model.GetDeclaredSymbol(m)!;
                    if (heapy.Contains(me)) continue;
                    if (!me.IsStatic && m is not ConstructorDeclarationSyntax && IsShared(me.ContainingType)
                        || m.DescendantNodes().Any(n => FnCall(n) != null) // a lambda may do anything with shared objects
                        || m.DescendantNodes().Any(n => n is VariableDeclaratorSyntax cellVar && model.GetDeclaredSymbol(cellVar) is { } cellSym && cells.ContainsKey(cellSym))
                        || m.DescendantNodes().Any(n => n is ExpressionSyntax x && (x is not TypeSyntax || x.Parent is not (VariableDeclarationSyntax or ParameterSyntax)) && IsShared(model.GetTypeInfo(x).Type)
                            || n is ExpressionSyntax y && model.GetSymbolInfo(y).Symbol is { } used && heapy.Contains(used is IMethodSymbol { AssociatedSymbol: { } prop } ? prop : used)))
                        changed |= heapy.Add(me);
                }
                // one virtual method, one signature: all the classes' versions take the heap or none does
                foreach (var slot in slots.Where(sl => sl.Any(heapy.Contains))) foreach (var m in slot) changed |= heapy.Add(m);
            }
        }
        return heapy.Contains(member);
    }
    // Does it change the heap: make a shared object, or change one (or something kept inside one)? Only those get
    // the heap as `mut`; the others read it, which is all a drawing method of a window is allowed to do.
    HashSet<ISymbol>? heapWriters;
    static readonly HashSet<string> Mutators = ["Add", "Insert", "RemoveAt", "Remove", "Clear", "Sort", "Reverse", "TryAdd", "Append", "AppendLine", "AddRange"];
    bool Writes(ISymbol? member)
    {
        if (!Heapy(member)) return false;
        if (heapWriters == null)
        {
            heapWriters = new(ByDefinition.It);
            var code = model.Nodes.Where(n => n is BaseMethodDeclarationSyntax || n is PropertyDeclarationSyntax { ExpressionBody: not null }).ToList();
            bool Through(ExpressionSyntax e) => e.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(x => IsShared(model.GetTypeInfo(x).Type));
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var m in code)
                {
                    var me = model.GetDeclaredSymbol(m)!;
                    if (heapWriters.Contains(me)) continue;
                    var inShared = !me.IsStatic && m is not ConstructorDeclarationSyntax && IsShared(me.ContainingType);
                    // is this place inside a shared object?
                    bool Inside(ExpressionSyntax place) => Unparen(place) switch
                    {
                        MemberAccessExpressionSyntax ma => Through(ma.Expression) || inShared && Unparen(ma.Expression) is ThisExpressionSyntax || Inside(ma.Expression),
                        ElementAccessExpressionSyntax el => Through(el.Expression) || Inside(el.Expression),
                        IdentifierNameSyntax id => inShared && IsData(model.GetSymbolInfo(id).Symbol),
                        _ => false,
                    };
                    bool Changes(SyntaxNode n) => n switch
                    {
                        BaseObjectCreationExpressionSyntax made => IsShared(model.GetTypeInfo(made).Type) || model.GetSymbolInfo(made).Symbol is { } ctor && heapWriters.Contains(ctor),
                        AssignmentExpressionSyntax set => Inside(set.Left),
                        PrefixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" } pre => Inside(pre.Operand),
                        PostfixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" } post => Inside(post.Operand),
                        InvocationExpressionSyntax fnCall when FnCall(fnCall) != null => true,
                        VariableDeclaratorSyntax cellVar => model.GetDeclaredSymbol(cellVar) is { } cellSym && cells.ContainsKey(cellSym),
                        InvocationExpressionSyntax inv when model.GetSymbolInfo(inv).Symbol is IMethodSymbol callee =>
                            heapWriters.Contains(callee)
                            || inv.Expression is MemberAccessExpressionSyntax call && Inside(call.Expression) && (Mine(callee) ? mutThis.Contains(callee) : Mutators.Contains(callee.Name))
                            || Mine(callee) && inv.ArgumentList.Arguments.Where((a, i) => i < callee.Parameters.Length && Mut(callee.Parameters[i])).Any(a => Inside(a.Expression)),
                        ExpressionSyntax read => model.GetSymbolInfo(read).Symbol is IPropertySymbol prop && heapWriters.Contains(prop),
                        _ => false,
                    };
                    if (m.DescendantNodes().Any(Changes)) changed |= heapWriters.Add(me);
                }
                foreach (var slot in slots.Where(sl => sl.Any(heapWriters.Contains))) foreach (var m in slot) changed |= heapWriters.Add(m);
            }
        }
        return heapWriters.Contains(member!);
    }
    // A public function of a library takes numbers only, so it starts with a heap of its own.
    bool Exported(ISymbol? m) => !IsExe && m is IMethodSymbol { IsStatic: true, MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public };
    bool TakesHeap(ISymbol? member) => Heapy(member) && !Exported(member);
    string Heap(ISymbol? member, bool more) => TakesHeap(member) ? (Writes(member) ? "mut sangre_heap" : "sangre_heap") + (more ? ", " : "") : "";
    string HeapPar(ISymbol? member, bool more) => TakesHeap(member) ? (Writes(member) ? "mut " : "") + "sangre_heap: SangreHeap" + (more ? ", " : "") : "";
    void NewHeap()
    {
        Line("let sangre_heap: SangreHeap = SangreHeap {}");
        foreach (var shared in SharedNames.Order()) Line($"sangre_heap.{shared}.push({shared} {{}})");
        if (collects) foreach (var shared in SharedNames.Order()) Line($"sangre_heap.sangre_born_{shared}.push(0u64)");
        if (collects) Line("let sangre_mark: u64 = 0u64");
    }
    bool Mut(IParameterSymbol p) => IsSpan(p.Type) || mutParams.Contains(p) && !IsShared(p.Type);

    // ---- Generics in your own classes. Blood gets one struct per use: Box<int> is Box_i32, Box<string> is Box_str,
    // each with its own copy of the methods. While a copy is written, typeArgs says what T is.
    readonly Dictionary<ISymbol, ITypeSymbol> typeArgs = new(SymbolEqualityComparer.Default);
    readonly List<INamedTypeSymbol> instances = [];
    static bool Open(ITypeSymbol? t) => t switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol a => Open(a.ElementType),
        INamedTypeSymbol n => n.TypeArguments.Any(Open),
        _ => false,
    };
    ITypeSymbol? Real(ITypeSymbol? t) => typeArgs.Count == 0 || !Open(t) ? t : t switch
    {
        ITypeParameterSymbol p => typeArgs.TryGetValue(p, out var real) ? real : t,
        IArrayTypeSymbol a => model.Array(Real(a.ElementType)!),
        INamedTypeSymbol n => n.OriginalDefinition.Construct(n.TypeArguments.Select(x => Real(x)!).ToArray()),
        _ => t,
    };
    bool SetArgs(INamedTypeSymbol inst)
    {
        typeArgs.Clear();
        // the class itself, and the generic classes it builds on: their T is known as well
        for (INamedTypeSymbol? t = inst; t != null; t = t.BaseType)
            for (var i = 0; i < t.TypeArguments.Length; i++)
                if (t.TypeArguments[i] is not ITypeParameterSymbol) typeArgs[t.OriginalDefinition.TypeParameters[i]] = t.TypeArguments[i];
        return true;
    }
    IEnumerable<INamedTypeSymbol> Insts(INamedTypeSymbol type) => type.IsGenericType ? instances.Where(i => SymbolEqualityComparer.Default.Equals(i.OriginalDefinition, type)).ToList() : [type];

    // Every Box<int>, Pair<string, int>... the program uses, also the ones a generic class uses inside itself.
    void Instances(List<SyntaxNode> all)
    {
        void Collect(ITypeSymbol? t)
        {
            if (t is IArrayTypeSymbol a) Collect(a.ElementType);
            if (t is not INamedTypeSymbol { IsGenericType: true } n || Open(n)) return;
            foreach (var arg in n.TypeArguments) Collect(arg);
            if (!Mine(n) || n.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Interface) || instances.Contains(n, SymbolEqualityComparer.Default)) return;
            instances.Add((INamedTypeSymbol)n.WithNullableAnnotation(NullableAnnotation.NotAnnotated));
            Collect(n.BaseType);
            foreach (var asked in n.Interfaces) Collect(asked);
        }
        foreach (var td in all.OfType<TypeDeclarationSyntax>())
            if (model.GetDeclaredSymbol(td) is { IsGenericType: false } plain) { Collect(plain.BaseType); foreach (var asked in plain.Interfaces) Collect(asked); }
        // Generic methods the same way: Largest<int> and Largest<string> are two Blood functions.
        void Look(IEnumerable<SyntaxNode> nodes)
        {
            foreach (var node in nodes.Where(x => x is ExpressionSyntax))
            {
                Collect(model.GetTypeInfo(node).Type);
                if (node is not InvocationExpressionSyntax || model.GetSymbolInfo(node).Symbol is not IMethodSymbol { IsGenericMethod: true } called || !Mine(called)) continue;
                var use = called.OriginalDefinition.Construct(called.TypeArguments.Select(x => Real(x)!).ToArray());
                // in a generic class the method is made once for each use of the class as well
                var owner = called.ContainingType.IsGenericType ? Real(called.ContainingType) as INamedTypeSymbol : null;
                if (use.TypeArguments.Any(Open) || owner != null && Open(owner)) continue;
                if (methodInstances.Any(x => SymbolEqualityComparer.Default.Equals(x, use)) && methodOwners[methodInstances.FindIndex(x => SymbolEqualityComparer.Default.Equals(x, use))].Any(o => SymbolEqualityComparer.Default.Equals(o, owner))) continue;
                foreach (var arg in use.TypeArguments) Collect(arg);
                Collect(owner);
                var known = methodInstances.FindIndex(x => SymbolEqualityComparer.Default.Equals(x, use));
                if (known < 0) { methodInstances.Add(use); methodOwners.Add([]); known = methodInstances.Count - 1; }
                methodOwners[known].Add(owner);
                walks.Add((owner, use));
            }
        }
        Look(all);
        int i = 0, j = 0;
        drain = () =>
        {
        while (i < instances.Count || j < walks.Count)
        {
            typeArgs.Clear();
            if (i < instances.Count)
            {
                SetArgs(instances[i]);
                Look(instances[i++].DeclaringSyntaxReferences[0].GetSyntax().DescendantNodes());
            }
            else
            {
                if (walks[j].Owner is { } owner) SetArgs(owner);
                SetMethodArgs(walks[j].Use);
                Look(walks[j++].Use.DeclaringSyntaxReferences[0].GetSyntax().DescendantNodes());
            }
        }
        typeArgs.Clear();
        };
        drain();
    }
    Action drain = () => { };

    // A virtual generic method: Pick<int> on the base class means Pick<int> in every class that overrides it.
    void VirtualInstances()
    {
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var use in methodInstances.ToList())
            {
                foreach (var slot in slots.Where(x => x.Contains(use, ByDefinition.It)))
                foreach (var m in slot.Where(m => m.TypeParameters.Length == use.TypeArguments.Length))
                {
                    var same = m.OriginalDefinition.Construct(use.TypeArguments.ToArray());
                    var owner = m.ContainingType.IsGenericType ? m.ContainingType : null;
                    var known = methodInstances.FindIndex(x => SymbolEqualityComparer.Default.Equals(x, same));
                    if (known >= 0 && methodOwners[known].Contains(owner, SymbolEqualityComparer.Default)) continue;
                    if (known < 0) { methodInstances.Add(same); methodOwners.Add([]); known = methodInstances.Count - 1; }
                    methodOwners[known].Add(owner); walks.Add((owner, same));
                    changed = true;
                }
            }
            drain();
        }
    }
    readonly List<IMethodSymbol> methodInstances = [];
    readonly List<List<INamedTypeSymbol?>> methodOwners = []; // beside methodInstances: the uses of its generic class, or null
    readonly List<(INamedTypeSymbol? Owner, IMethodSymbol Use)> walks = [];
    void SetMethodArgs(IMethodSymbol use)
    {
        for (var i = 0; i < use.TypeArguments.Length; i++) typeArgs[use.OriginalDefinition.TypeParameters[i]] = use.TypeArguments[i];
    }
    // The end of a generic method's name: Largest_i32. Inside the method itself T is read through typeArgs.
    string Gen(IMethodSymbol m) => !m.IsGenericMethod ? ""
        : "_" + string.Join("_", m.TypeArguments.Select(a => new string(Ty(a, m.DeclaringSyntaxReferences[0].GetSyntax()).Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_').ToArray()).Trim('_')));

    public readonly StringBuilder Blood = new(), Bindings = new();
    public readonly List<string> Exports = [];
    public bool IsExe, IsUi;
    // For a window program: what its window is opened with, and whether it is only a window (no files, no server,
    // no store, no pictures, no shared objects), which is what the browser target builds today.
    public string WebTitle = "", WebState = "", WebWhyNot = "";
    public bool Terminal;   // --target terminal: views are drawn with Blood's tui package, in whole cells
    readonly Stack<bool> termRows = new([false]); int termScrolls;   // is the container being filled a row? A Space grows along it.
    string StoreNeed => UsesStore ? ", SangreDb" : "";
    // Http.Serve: the method that answers (LocalHttp named it SangreServed), as the server's layer calls it.
    public (string Needs, string Call)? Served
    {
        get
        {
            var decl = model.Nodes.OfType<MethodDeclarationSyntax>().FirstOrDefault(d => d.Identifier.Text == "SangreServed");
            if (decl == null || model.GetDeclaredSymbol(decl) is not IMethodSymbol sym) return null;
            if (TakesHeap(sym)) throw new Unsupported(decl, "a method for Http.Serve that uses objects of a class; keep what it needs in files or the store");
            var call = $"{Fn(sym)}(method, url, bearer, headers, body)";
            return ("std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns, std.tasks.Tasks" + StoreNeed,
                throws.Contains(sym) || io.Contains(sym) ? $"try {{ {call}? }} catch {{ _ => \"\" }}" : call);
        }
    }
    public bool UsesImages => model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol { Name: "Image" or "Avatar", ContainingType: { Name: "View", ContainingNamespace.Name: "Sangre" } });
    string ImageNeed(IMethodSymbol sym) => UsesImages && sym.Parameters.Any(p => p.Type is { Name: "View", ContainingNamespace.Name: "Sangre" }) ? " needs { SangreImages }" : "";
    public bool UsesSigning => model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol { Name: "SigningKey" or "PublicKey" or "Sign" or "Signed" or "Encode" or "Decode", ContainingType: { Name: "Secret", ContainingNamespace.Name: "Sangre" } });
    public bool UsesPictures => model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol { ContainingType: { Name: "Pictures", ContainingNamespace.Name: "Sangre" } });
    public bool UsesSql => model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol { ContainingType: { Name: "Sql", ContainingNamespace.Name: "Sangre" } });
    public bool UsesStore => model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol { ContainingType: { Name: "Store", ContainingNamespace.Name: "Sangre" } });
    public bool UsesHttp => model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => model.GetSymbolInfo(i).Symbol is IMethodSymbol { ContainingType: { Name: "Http", ContainingNamespace.Name: "Sangre" } });
    public string? OnlyMain; // `sangre test`: the class whose Main runs; any other Main is left out
    IMethodSymbol? appRun; // the Sangre.App.Run<State, Msg> call, when this is a UI program
    int keys;
    readonly Stack<ForStatementSyntax?> loops = new(); // innermost loop; non-null when it is a `for`
    readonly HashSet<ISymbol> throws = new(ByDefinition.It);    // methods an exception can leave
    readonly HashSet<ISymbol> io = new(ByDefinition.It);        // methods that (transitively) write to the console
    readonly HashSet<ISymbol> mutParams = new(ByDefinition.It); // parameters whose array, list or object gets changed
    readonly HashSet<ISymbol> mutThis = new(ByDefinition.It);   // instance methods that change their own object
    int depth;

    static readonly HashSet<string> Keywords =
        ["fn", "let", "mut", "move", "loop", "match", "test", "view", "needs", "fails", "fail", "is", "pub", "priv",
         "provide", "defer", "errdefer", "linear", "service", "layer", "impl", "trait", "type", "assert", "race", "catch", "try", "main"];

    // The bridge: .NET members that Sangre re-implements instead of translating. {0} is the receiver of an
    // instance member, then come the arguments; {T} is the Blood name of the result type. Targets are either
    // Blood's own library or a function in runtime.blood.
    static readonly Dictionary<string, string> Bridge = new()
    {
        ["String.Contains"] = "{0}.contains({1})",
        // Strings compare as .NET does for plain (ASCII) text: letters before case, "a" < "A" < "b".
        // ponytail: letters outside ASCII (ñ, é) go by code point after all of those; .NET places them by culture.
        ["IComparable.CompareTo"] = "sangre_cmp({0}, {1})",
        ["Int32.CompareTo"] = "sangre_cmp({0}, {1})",
        ["Double.CompareTo"] = "sangre_cmp({0}, {1})",
        ["String.CompareTo"] = "sangre_cmp_str({0}, {1})", ["String.CompareOrdinal"] = "sangre_cmp_str({0}, {1})",
        ["String.Compare/2"] = "sangre_cmp_str({0}, {1})",
        ["String.StartsWith"] = "{0}.starts_with({1})",
        ["String.EndsWith"] = "{0}.ends_with({1})",
        ["String.Trim"] = "{0}.trim()",
        ["String.Replace"] = "{0}.replace({1}, {2})",
        ["String.Split"] = "{0}.split({1})",
        ["String.Substring"] = "sangre_substring({0}, {1}, {2})",
        ["Int32.Parse"] = "sangre_parse_i32({0})?", // throws FormatException or OverflowException, as in C#
        ["Environment.Exit"] = "sangre_exit({0})",
        // Files. A file that cannot be read or written ends the program with the system's message; C# would throw.
        ["File.ReadAllText"] = "sangre_read_text({0})?",
        ["File.ReadAllLines"] = "sangre_read_text({0})?.lines()",
        ["File.WriteAllText"] = "std.sys.Fs.write({0}, std.bytes.of_str({1}))?",
        ["File.AppendAllText"] = "sangre_append_text({0}, {1})?",
        ["File.Exists"] = "std.sys.Fs.exists({0})?",
        ["File.Delete"] = "std.sys.Fs.remove({0})?",
        ["File.Move"] = "std.sys.Fs.rename({0}, {1})?",
        ["Directory.GetFiles"] = "sangre_list_files({0})?",
        ["Shell.Run"] = "sangre_run({0}, {1})?",
        ["Http.Get"] = "sangre_http(\"GET\", {0}, [], \"\")", ["Http.Post"] = "sangre_http(\"POST\", {0}, [], {1})",
        ["Http.Send"] = "sangre_http({0}, {1}, {2}, {3})", ["Http.Ask"] = "sangre_http_ask({0}, {1}, {2}, {3})", ["Http.Upload"] = "sangre_http_file({0}, {1}, {2}, {3}, true)", ["Http.Download"] = "sangre_http_file(\"GET\", {0}, {1}, {2}, false)", ["Store.Answer"] = "sangre_store({0}, {1}, {2})",
        ["Json.Raw"] = "sangre_json_raw({0}, {1})", ["Json.Text"] = "sangre_json_text({0}, {1})", ["Json.Number"] = "sangre_json_number({0}, {1})",
        ["Json.Has"] = "(sangre_json_raw({0}, {1}).len() > 0)", ["Json.Count"] = "sangre_json_count({0}, {1})", ["Json.Keys"] = "sangre_json_keys({0}, {1})",
        ["Json.Quote"] = "std.json.encode({0})", ["Json.Bytes"] = "sangre_json_bytes({0})", ["Json.FromBytes"] = "sangre_json_unbytes({0})", ["Json.Matches"] = "sangre_crit({0}, {1})", ["Http.Unescape"] = "sangre_unescape({0})", ["Http.ReplyFile"] = "sangre_reply_file({0}, {1}, {2})", ["Http.ReplyBytes"] = "sangre_reply_bytes({0}, {1}, {2})", ["Http.Alone"] = "\"\\u{{2}}\"", ["Http.Escape"] = "sangre_escape({0})", ["Sql.Query"] = "sangre_sql({0}, {1}, {2})", ["Sql.Ask"] = "sangre_sql_ask({0}, {1}, {2})", ["Http.SangreServe"] = "sangre_serve({0}, {1}, {2}, {3}, {4}, {5})", ["Http.Reply"] = "sangre_reply_text({0}, {1}, [])", ["Http.ReplyWith"] = "sangre_reply_text({0}, {1}, {2})",
        ["Secret.SigningKey"] = "sangre_sign_key()", ["Secret.PublicKey"] = "sangre_sign_public({0})", ["Secret.Sign"] = "sangre_sign({0}, {1})", ["Secret.Signed"] = "sangre_sign_check({0}, {1}, {2})", ["Secret.Encode"] = "sangre_text_encode({0})", ["Secret.Decode"] = "sangre_text_decode({0})",
        ["Secret.Typed"] = "sangre_secret({0}, {1})",
        ["Secret.Hash"] = "sangre_secret_hash({0})", ["Secret.Check"] = "sangre_secret_check({0}, {1})", ["Secret.Token"] = "sangre_random_hex(32)", ["Secret.Digest"] = "sangre_secret_digest({0})", ["Secret.Hmac"] = "sangre_hmac({0}, {1})", ["Secret.Hex"] = "sangre_text_hex({0})", ["Secret.HexToBase64"] = "sangre_hex_base64({0})", ["Secret.Base64ToHex"] = "sangre_base64_hex({0})",
        ["Clock.Seconds"] = "(std.sys.Clock.wall().ns / 1000000000).to_i32()", ["Pictures.Fit"] = "sangre_picture_fit({0}, {1}, {2}, {3}, {4})", ["Files.ToBase64"] = "sangre_file_base64({0})", ["Files.FromBase64"] = "sangre_base64_file({0}, {1})",
        ["Directory.GetDirectories"] = "sangre_list_dirs({0})?",
        ["Directory.GetCurrentDirectory"] = "std.sys.Fs.resolve(\".\")?",
        ["Directory.Exists"] = "std.sys.Fs.exists({0})?",
        ["Directory.CreateDirectory"] = "std.sys.Fs.make_dir_all({0})?",
        ["Path.GetFileName"] = "sangre_file_name({0})",
        ["Path.GetExtension"] = "sangre_extension({0})",
        ["Path.GetFileNameWithoutExtension"] = "sangre_file_stem({0})",
        ["Path.Combine"] = "std.path.join({0}, {1})",
        ["String.Substring/1"] = "sangre_substring({0}, {1}, {0}.len().to_i32() - ({1}))",
        ["String.IndexOf"] = "sangre_find({0}, {1})",
        ["String.IndexOf/2"] = "sangre_find_from({0}, {1}, {2})",
        ["String.LastIndexOf"] = "sangre_rfind({0}, {1})",
        ["String.ToUpper"] = "std.text.upper({0})",
        ["String.ToLower"] = "std.text.lower({0})",
        ["String.TrimStart"] = "std.text.trim_start({0})",
        ["String.TrimEnd"] = "std.text.trim_end({0})",
        ["String.PadLeft"] = "sangre_pad({0}, {1}, true)",
        ["String.PadRight"] = "sangre_pad({0}, {1}, false)",
        ["String.Join"] = "std.text.join({1}, {0})",
        ["String.IsNullOrEmpty"] = "({0}.len() == 0)",
        ["Geo.Metres"] = "sangre_geo_metres({0}, {1}, {2}, {3})",
        ["Math.Max"] = "std.num.max({0}, {1})",
        ["Math.Min"] = "std.num.min({0}, {1})",
        ["Math.Abs"] = "sangre_abs_{T}({0})",
        ["Math.Sin"] = "std.f64.sin({0})", ["Math.Cos"] = "std.f64.cos({0})", ["Math.Tan"] = "std.f64.tan({0})",
        ["Math.Atan2"] = "std.f64.atan2({0}, {1})", ["Math.Sqrt"] = "std.f64.sqrt({0})", ["Math.Pow"] = "std.f64.pow({0}, {1})",
        ["Math.Floor"] = "std.f64.floor({0})", ["Math.Ceiling"] = "std.f64.ceil({0})", ["Math.Exp"] = "std.f64.exp({0})", ["Math.Log"] = "std.f64.ln({0})",
        ["Thread.Sleep"] = "sangre_sleep({0})",
    };

    static string Id(string name) => Keywords.Contains(name) ? "r#" + name : name;
    static bool Same(ITypeSymbol? a, ITypeSymbol? b) => SymbolEqualityComparer.Default.Equals(a, b);
    static bool Same2(ISymbol? a, ISymbol? b) => a != null && SymbolEqualityComparer.Default.Equals(a, b);
    static bool IsString(ITypeSymbol? t) => t?.SpecialType == SpecialType.System_String;
    // A StringBuilder is a Blood str that gets pushed to.
    static bool IsBuilder(ITypeSymbol? t) => t is { Name: "StringBuilder", ContainingNamespace.Name: "Text" };
    static ExpressionSyntax Unparen(ExpressionSyntax e) => e is ParenthesizedExpressionSyntax p ? Unparen(p.Expression) : e;

    static bool IsList(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "List", TypeArguments.Length: 1, ContainingNamespace.Name: "Generic" };
    // Span<int>: memory the caller owns, such as a web page's pixels. In Blood a slice, written in place.
    static bool IsSpan(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "Span", TypeArguments: [{ SpecialType: >= SpecialType.System_SByte and <= SpecialType.System_Double }] };
    static bool IsSeq(ITypeSymbol? t) => t is IArrayTypeSymbol || IsList(t) || IsSpan(t); // both are a Blood Vec
    // Dictionary<K, V> is Blood's OrderedMap: it keeps the order in which keys were added, as .NET does in practice.
    // HashSet<T> is the same map with nothing behind each key, so it too keeps the order things were added in.
    static bool IsSet(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "HashSet", TypeArguments.Length: 1, ContainingNamespace.Name: "Generic" };
    static bool IsDict(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "Dictionary", TypeArguments.Length: 2, ContainingNamespace.Name: "Generic" } || IsSet(t);
    static bool IsDictPart(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "KeyCollection" or "ValueCollection" or "KeyValuePair", ContainingNamespace.Name: "Generic" } or { ContainingType.Name: "Dictionary" };
    static readonly HashSet<string> DictWrites = ["Add", "Clear", "Remove", "TryAdd"];
    string DictArgs(ITypeSymbol t, SyntaxNode at) => $"<{Ty(((INamedTypeSymbol)t).TypeArguments[0], at)}, {(IsSet(t) ? "bool" : Ty(((INamedTypeSymbol)t).TypeArguments[1], at))}>";
    // List<T> methods that change the list: the receiver has to be writable.
    static readonly HashSet<string> ListWrites = ["Add", "Clear", "RemoveAt", "Insert", "Remove", "Reverse", "Sort"];

    // A class with objects: it becomes a Blood struct with one owner. ponytail: no sharing, no null, no inheritance.
    bool IsObj(ITypeSymbol? t) => t is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface, IsStatic: false, SpecialType: SpecialType.None } && Mine(t);
    static bool IsAuto(IPropertySymbol p) => p.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, p));
    // A field or auto-property of an object: one Blood struct field.
    bool IsData(ISymbol? s) => s is { IsStatic: false } and (IFieldSymbol or IPropertySymbol) && Mine(s) && (s is not IPropertySymbol p || IsAuto(p) || p.ContainingType.TypeKind == TypeKind.Interface);
    bool IsComputed(ISymbol? s) => s is IPropertySymbol { IsStatic: false, ContainingType.TypeKind: not TypeKind.Interface } p && Mine(p) && !IsAuto(p);
    IEnumerable<(string Name, ITypeSymbol Type, ExpressionSyntax? Init)> Data(INamedTypeSymbol t)
    {
        foreach (var m in t.GetMembers().Where(m => !m.IsImplicitlyDeclared && IsData(m)))
            if (m is IFieldSymbol f) yield return (Field(f), f.Type, (f.DeclaringSyntaxReferences[0].GetSyntax() as VariableDeclaratorSyntax)?.Initializer?.Value);
            else yield return (Field(m), ((IPropertySymbol)m).Type, (m.DeclaringSyntaxReferences[0].GetSyntax() as PropertyDeclarationSyntax)?.Initializer?.Value);
    }
    // The name of a field in Blood. All classes of a family are one struct there, so when two of them have a field
    // of the same name with different types (Tagged<int>.Tag and Tagged<string>.Tag), each type gets its own: Tag_i32, Tag_str.
    readonly HashSet<(string Family, string Name)> clashes = [];
    string Field(ISymbol f)
    {
        if (clashes.Count == 0 || !family.TryGetValue(f.ContainingType, out var fam) || !clashes.Contains((fam, f.Name))) return f.Name;
        var type = Real(f is IFieldSymbol field ? field.Type : ((IPropertySymbol)f).Type)!;
        return $"{f.Name}_{Mangle(TyDecl(type, f.DeclaringSyntaxReferences[0].GetSyntax()))}";
    }

    // The variable, or the object itself, that an expression such as a.b[i].c hangs on.
    (ISymbol? Var, bool This) Root(ExpressionSyntax e)
    {
        e = Unparen(e);
        while (true)
        {
            if (IsShared(model.GetTypeInfo(e).Type)) return (null, false); // a change through a shared object lands in the heap, not in the variable
            if (e is MemberAccessExpressionSyntax ma && model.GetSymbolInfo(ma).Symbol is IFieldSymbol or IPropertySymbol) e = Unparen(ma.Expression);
            else if (e is ElementAccessExpressionSyntax el)
            {
                // Reading from a Dictionary gives a copy, so a change through it would be lost without a word.
                if (IsDict(model.GetTypeInfo(el.Expression).Type)) throw Share(el, model.GetTypeInfo(el).Type, "changing a value inside a Dictionary in place (assign it again: d[key] = value)");
                e = Unparen(el.Expression);
            }
            else break;
        }
        if (e is ThisExpressionSyntax) return (null, true);
        var s = model.GetSymbolInfo(e).Symbol;
        return s is ILocalSymbol or IParameterSymbol ? (s, false) : (null, IsData(s));
    }

    // What a node changes in place. Changing a foreach variable also changes the list it walks over.
    IEnumerable<(ISymbol? Var, bool This)> Touched(SyntaxNode node)
    {
        foreach (var direct in TouchedDirect(node))
        {
            var r = direct;
            yield return r;
            // A foreach variable, or a second name for an object (`var doc = s.Docs[i]`): what it names is changed too.
            while (r.Var is ILocalSymbol l)
            {
                var decl = l.DeclaringSyntaxReferences[0].GetSyntax();
                if (decl is ForEachStatementSyntax loop) r = Root(loop.Expression);
                else if (decl is VariableDeclaratorSyntax { Initializer.Value: { } named } && IsAliasInit(l.Type, named)) r = Root(named);
                else break;
                yield return r;
            }
        }
    }

    // The target of an assignment, the receiver of a changing call, an argument the callee changes.
    IEnumerable<(ISymbol? Var, bool This)> TouchedDirect(SyntaxNode node)
    {
        ExpressionSyntax? written = node switch
        {
            AssignmentExpressionSyntax a => a.Left,
            PostfixUnaryExpressionSyntax p => p.Operand,
            PrefixUnaryExpressionSyntax p when p.OperatorToken.Text is "++" or "--" => p.Operand,
            _ => null,
        };
        if (written != null && Unparen(written) is ElementAccessExpressionSyntax slot && IsDict(model.GetTypeInfo(slot.Expression).Type)) yield return Root(slot.Expression);
        else if (written != null && !(Unparen(written) is IdentifierNameSyntax w && model.GetSymbolInfo(w).Symbol is ILocalSymbol or IParameterSymbol)) yield return Root(written);
        ArgumentListSyntax? args = null;
        IMethodSymbol? callee = null;
        if (node is InvocationExpressionSyntax inv)
        {
            var recv = (inv.Expression as MemberAccessExpressionSyntax)?.Expression;
            if (recv != null && IsBuilder(model.GetTypeInfo(recv).Type))
            {
                if (recv is not InvocationExpressionSyntax && ((MemberAccessExpressionSyntax)inv.Expression).Name.Identifier.Text is "Append" or "AppendLine" or "Clear") yield return Root(recv);
                yield break;
            }
            if (recv != null && model.GetTypeInfo(recv).Type is var rt && (IsList(rt) || IsDict(rt)))
            {
                if ((IsList(rt) ? ListWrites : DictWrites).Contains(((MemberAccessExpressionSyntax)inv.Expression).Name.Identifier.Text)) yield return Root(recv);
                yield break;
            }
            callee = model.GetSymbolInfo(inv).Symbol as IMethodSymbol;
            args = inv.ArgumentList;
            if (callee is { IsStatic: false } && mutThis.Contains(callee)) yield return recv != null ? Root(recv) : (null, true);
        }
        else if (node is BaseObjectCreationExpressionSyntax oc) { callee = model.GetSymbolInfo(oc).Symbol as IMethodSymbol; args = oc.ArgumentList; }
        if (callee == null || args == null) yield break;
        for (var i = 0; i < args.Arguments.Count && i < callee.Parameters.Length; i++)
            if (mutParams.Contains(callee.Parameters[i])) yield return Root(args.Arguments[i].Expression);
    }

    // ---- Exceptions. C# `throw` is Blood `fail SangreError { kind, message }`; `try`/`catch` is Blood's own.
    // ponytail: an exception is its type name and its message; own fields on an exception class when someone needs them.
    static readonly string[] KnownExceptions = ["System.Exception", "System.InvalidOperationException", "System.ArgumentException", "System.ArgumentNullException",
        "System.ArgumentOutOfRangeException", "System.FormatException", "System.OverflowException", "System.NotSupportedException", "System.NotImplementedException",
        "System.IndexOutOfRangeException", "System.DivideByZeroException", "System.IO.IOException", "System.IO.FileNotFoundException", "System.Collections.Generic.KeyNotFoundException"];
    static readonly HashSet<string> ThrowingBridge = ["Int32.Parse", "Enumerable.First", "Enumerable.Max", "Enumerable.Min"];
    readonly Dictionary<ISymbol, (string Kind, string Message)> caught = new(SymbolEqualityComparer.Default);
    readonly Stack<(string Kind, string Message)> catching = new();
    int tryIds;

    static bool IsException(ITypeSymbol? t)
    {
        for (; t != null; t = t.BaseType) if (t is { Name: "Exception", ContainingNamespace.Name: "System" }) return true;
        return false;
    }
    static bool Derives(ITypeSymbol? t, ITypeSymbol from)
    {
        for (; t != null; t = t.BaseType) if (SymbolEqualityComparer.Default.Equals(t, from)) return true;
        return false;
    }
    bool CatchesAll(CatchClauseSyntax c) => c.Filter == null && (c.Declaration == null || model.GetTypeInfo(c.Declaration.Type).Type is { Name: "Exception", ContainingNamespace.Name: "System" });

    // Can a file error (Io) or an exception (Thrown) leave this piece of code?
    (bool Io, bool Thrown) Raises(SyntaxNode n)
    {
        if (n is TryStatementSyntax t)
        {
            var body = Raises(t.Block);
            var left = t.Catches.Count == 0 ? body : (false, !t.Catches.Any(CatchesAll) && (body.Io || body.Thrown));
            foreach (var part in t.Catches.Select(c => (SyntaxNode)c).Append(t.Finally).Where(x => x != null && x != t.Block))
            {
                var r = (false, false);
                foreach (var child in part!.ChildNodes()) { var c = Raises(child); r = (r.Item1 || c.Io, r.Item2 || c.Thrown); }
                left = (left.Item1 || r.Item1, left.Item2 || r.Item2);
            }
            return left;
        }
        var io = n is InvocationExpressionSyntax inv && (IsConsole(inv) || IsFile(inv));
        var thrown = n is ThrowStatementSyntax or ThrowExpressionSyntax;
        if (FnCall(n) is { } shape) { io |= FnDoes(fnIo, shape); thrown |= FnDoes(fnThrows, shape); }
        if (n is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax && model.GetSymbolInfo(n).Symbol is IMethodSymbol callee)
        {
            io |= this.io.Contains(callee);
            thrown |= throws.Contains(callee) || callee.ContainingType is { Name: "Assert", ContainingNamespace.Name: "Sangre" or "Xunit" } || ThrowingBridge.Contains($"{callee.ContainingType.Name}.{callee.Name}");
        }
        foreach (var child in n.ChildNodes())
        {
            if (io && thrown) break;
            var c = Raises(child);
            io |= c.Io; thrown |= c.Thrown;
        }
        return (io, thrown);
    }

    string Throw(ExpressionSyntax? what, SyntaxNode at)
    {
        if (what == null)
            return catching.Count > 0 ? $"fail SangreError {{ kind: {catching.Peek().Kind}, message: {catching.Peek().Message} }}" : throw new Unsupported(at, "`throw;` outside a catch");
        if (Unparen(what) is IdentifierNameSyntax again && caught.TryGetValue(model.GetSymbolInfo(again).Symbol!, out var same))
            return $"fail SangreError {{ kind: {same.Kind}, message: {same.Message} }}";
        if (Unparen(what) is not BaseObjectCreationExpressionSyntax made || model.GetTypeInfo(made).Type is not { } type || !IsException(type))
            throw new Unsupported(at, "throwing anything but `new SomeException(message)` or the caught exception");
        // The message as .NET builds it: `message`, then "(Parameter 'x')" when the constructor takes a parameter name.
        var ctor = model.GetSymbolInfo(made).Symbol as IMethodSymbol;
        var given = made.ArgumentList?.Arguments.ToList() ?? [];
        if (made.Initializer != null || ctor == null || given.Count > ctor.Parameters.Length || ctor.Parameters.Take(given.Count).Any(p => p.Name is not ("message" or "paramName")) || given.Any(a => a.NameColon != null))
            throw new Unsupported(at, "an exception made with anything but a message and a parameter name");
        string? Given(string name) => ctor.Parameters.Take(given.Count).Select((p, i) => (p, i)).Where(x => x.p.Name == name).Select(x => Parts(given[x.i].Expression)).FirstOrDefault();
        var text = Given("message") ?? type.Name switch
        {
            "ArgumentNullException" => "Value cannot be null.",
            "ArgumentOutOfRangeException" => "Specified argument was out of the range of valid values.",
            "InvalidOperationException" => "Operation is not valid due to the current state of the object.",
            "NotImplementedException" => "The method or operation is not implemented.",
            "NotSupportedException" => "Specified method is not supported.",
            "ArgumentException" => "Value does not fall within the expected range.",
            _ => $"Exception of type '{type.ToDisplayString()}' was thrown.",
        };
        if (Given("paramName") is { } param) text += $" (Parameter '{param}')";
        return $"fail SangreError {{ kind: \"{type.Name}\", message: \"{text}\" }}";
    }

    // `kind == "A" || kind == "B"`: every exception type that a `catch (T)` takes.
    string CatchCondition(ITypeSymbol wanted, string kind)
    {
        var names = KnownExceptions.Select(model.Type).Where(x => x != null).Cast<ITypeSymbol>()
            .Concat(model.Nodes.OfType<ClassDeclarationSyntax>().Select(c => (ITypeSymbol)model.GetDeclaredSymbol(c)!).Where(IsException))
            .Where(x => Derives(x, wanted)).Select(x => x.Name).Distinct().ToList();
        if (names.Count == 0) names.Add(wanted.Name);
        return string.Join(" || ", names.Select(x => $"{kind} == \"{x}\""));
    }

    void Try(TryStatementSyntax t)
    {
        var parts = t.Catches.Select(c => (SyntaxNode)c.Block).Prepend(t.Block);
        if (t.Finally != null && parts.Any(b => b.DescendantNodes().Any(x => x is ReturnStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax)))
            throw new Unsupported(t, "return, break or continue inside a try that has a finally");
        var id = tryIds++;
        var (kind, message) = ($"sangre_kind{id}", $"sangre_message{id}");
        var body = Raises(t.Block);
        var escapes = Raises(t); // what still leaves the try and its catches; the finally cannot be skipped by it
        var guard = t.Finally != null && (t.Catches.Count == 0 ? body.Io || body.Thrown : escapes.Io || escapes.Thrown);
        if (guard) { Line("try {"); depth++; }

        void Handlers()
        {
            depth++;
            var first = true;
            var closed = false;
            foreach (var c in t.Catches)
            {
                if (c.Declaration is { Identifier.ValueText: not "" } named) caught[model.GetDeclaredSymbol(named)!] = (kind, message);
                var cond = c.Declaration == null || model.GetTypeInfo(c.Declaration.Type).Type is { Name: "Exception", ContainingNamespace.Name: "System" } ? null : CatchCondition(model.GetTypeInfo(c.Declaration.Type).Type!, kind);
                if (c.Filter != null) cond = cond == null ? Expr(c.Filter.FilterExpression) : $"({cond}) && {Atom(Expr(c.Filter.FilterExpression))}";
                Line(cond == null ? (first ? "if true {" : "} else {") : $"{(first ? "" : "} else ")}if {cond} {{");
                depth++;
                catching.Push((kind, message));
                foreach (var st in c.Block.Statements) Stmt(st);
                catching.Pop();
                depth--;
                first = false;
                if (cond == null) { closed = true; break; }
            }
            if (!closed) { Line("} else {"); Line($"    fail SangreError {{ kind: {kind}, message: {message} }}"); }
            Line("}");
            depth--;
        }

        if (t.Catches.Count == 0 || !body.Io && !body.Thrown)
        {
            Line("if true {"); // nothing to catch: only the scope of the block is kept
            depth++;
            foreach (var st in t.Block.Statements) Stmt(st);
            depth--;
            Line("}");
        }
        else
        {
            Line("try {");
            depth++;
            foreach (var st in t.Block.Statements) Stmt(st);
            depth--;
            Line("} catch {");
            depth++;
            if (body.Thrown)
            {
                Line($"SangreError {{ kind: {kind}, message: {message} }} => {{");
                Handlers();
                Line("}");
            }
            if (body.Io) // a file that cannot be read or written is an IOException for the catch
            {
                Line($"std.sys.IoError {{ path: sangre_path{id}, .. }} => {{");
                Line($"    let {kind}: str = \"IOException\"");
                Line($"    let {message}: str = \"Could not read or write '${{sangre_path{id}}}'\"");
                Handlers();
                Line("}");
            }
            depth--;
            Line("}");
        }
        if (guard)
        {
            depth--;
            Line("} catch {");
            Line("    sangre_leaving => {");
            depth += 2;
            foreach (var st in t.Finally!.Block.Statements) Stmt(st);
            Line("fail sangre_leaving");
            depth -= 2;
            Line("    }");
            Line("}");
        }
        if (t.Finally != null) foreach (var st in t.Finally.Block.Statements) Stmt(st);
    }

    bool Mine(ISymbol? s) => s != null && s.DeclaringSyntaxReferences.Any(r => model.Has(r.SyntaxTree));
    static bool IsView(ITypeSymbol? t) => t is { Name: "View", ContainingNamespace.Name: "Sangre" };
    static bool IsValue(ITypeSymbol? t) => t is { Name: "Value", ContainingNamespace.Name: "Sangre" };
    // In Blood every window message is one struct: which message, and the number or text it carries.
    string Msg(ExpressionSyntax kind, string extra = "") => $"SangreMsg {{ kind: {Expr(kind)}{extra} }}";
    readonly List<string> loopKeys = []; // counters of the loops around the current view call: they keep widget keys apart
    int loopIds;
    bool drawing;
    bool IsAppRun(InvocationExpressionSyntax inv) => model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "Run", ContainingType: { Name: "App", ContainingNamespace.Name: "Sangre" } };

    // The type of a declared field, parameter or result: `string?` and `int?` are Blood's Option.
    string TyDecl(ITypeSymbol t, SyntaxNode at) => t is not ITypeParameterSymbol && IsNullableType(t) ? $"Option<{Ty(Bare(t), at)}>" : Ty(t, at);

    string Ty(ITypeSymbol? t, SyntaxNode at) => t switch
    {
        _ when typeArgs.Count > 0 && Open(t) && !Open(Real(t)) => Ty(Real(t), at),
        _ when IsShared(t) => "u64",
        INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } invoke } => FnSig(invoke, at),
        // (int, string) is a Blood tuple
        INamedTypeSymbol { IsTupleType: true } tuple => $"({string.Join(", ", tuple.TupleElements.Select(x => IsNullableType(x.Type) ? throw new Unsupported(at, "a tuple with a part that may be null") : Ty(x.Type, at)))})",
        ITypeParameterSymbol => throw new Unsupported(at, "a generic type here (generic methods and generic classes that are never used are not translated)"),
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } maybe => $"Option<{Ty(maybe.TypeArguments[0], at)}>",
        IArrayTypeSymbol { Rank: 1 } a => $"Vec<{Ty(a.ElementType, at)}>",
        INamedTypeSymbol sp when IsSpan(sp) => $"[{Ty(sp.TypeArguments[0], at)}]",
        INamedTypeSymbol l when IsList(l) => $"Vec<{Ty(l.TypeArguments[0], at)}>",
        INamedTypeSymbol d when IsDict(d) => $"std.OrderedMap{DictArgs(d, at)}",
        _ when IsView(t) && appRun != null => Terminal ? "tui.View<SangreMsg>" : "ui.View<SangreMsg>",
        _ when IsValue(t) => "SangreMsg",
        _ when IsBuilder(t) => "str",
        INamedTypeSymbol { TypeKind: TypeKind.Enum or TypeKind.Struct or TypeKind.Class or TypeKind.Interface, IsStatic: false, SpecialType: SpecialType.None } n when Mine(n) => TypeName(n),
        _ => t?.SpecialType switch
        {
            SpecialType.System_SByte => "i8", SpecialType.System_Byte => "u8",
            SpecialType.System_Int16 => "i16", SpecialType.System_UInt16 => "u16",
            SpecialType.System_Int32 => "i32", SpecialType.System_UInt32 => "u32",
            SpecialType.System_Int64 => "i64", SpecialType.System_UInt64 => "u64",
            SpecialType.System_Single => "f32", SpecialType.System_Double => "f64",
            SpecialType.System_Boolean => "bool", SpecialType.System_String => "str",
            _ => throw new Unsupported(at, $"type '{t}'"),
        },
    };

    StatementSyntax? marking; // the C# statement whose first Blood line is about to be written
    void Line(string s)
    {
        Blood.Append(' ', depth * 4).Append(s);
        if (marking != null && !s.Contains('\n'))
        {
            var where = marking.GetLocation().GetLineSpan();
            Blood.Append($"\u0001{where.Path}\u0002{where.StartLinePosition.Line + 1}");
            marking = null;
        }
        Blood.AppendLine();
    }

    bool IsConsole(InvocationExpressionSyntax inv) => model.GetSymbolInfo(inv).Symbol is IMethodSymbol
        { Name: "Write" or "WriteLine", ContainingType: { Name: "Console", ContainingNamespace.Name: "System" } };
    bool IsFile(InvocationExpressionSyntax inv) => model.GetSymbolInfo(inv).Symbol is IMethodSymbol { ContainingType: { Name: "File" or "Directory", ContainingNamespace.Name: "IO" } or { Name: "Shell" or "Http" or "Store" or "Sql" or "Secret" or "Files" or "Clock", ContainingNamespace.Name: "Sangre" } or { Name: "Environment", ContainingNamespace.Name: "System" } or { Name: "Thread", ContainingNamespace.Name: "Threading" } };

    // ---- Lambdas and methods as values (Func, Action, your own delegates).
    // Blood can keep a function in a variable only when it captures nothing. So, as the C# compiler does, each
    // lambda becomes a function of its own, and its value is a small record: which lambda, and what it captured.
    // One record type per shape (`SangreFn_i32_to_str`), and one function per shape that calls the right lambda.
    // What is captured is copied when the lambda is made, so a captured variable may not change afterwards
    // (an object may: lambdas hold shared objects by reference, as in C#).
    sealed class FnValue
    {
        public required SyntaxNode Node; public required int Id; public required string Sig; public required IMethodSymbol Invoke;
        public List<ISymbol> Captures = []; public bool This; public IMethodSymbol? Group; public INamedTypeSymbol? Owner;
    }
    readonly List<FnValue> fnValues = [];
    readonly Dictionary<SyntaxNode, FnValue> fnOf = [];
    readonly Dictionary<string, (List<string> Pars, string Ret)> fnSigs = [];
    readonly HashSet<string> fnIo = [], fnThrows = [];
    static bool FnDoes(HashSet<string> set, string sig) => sig == "*" ? set.Count > 0 : set.Contains(sig);

    IMethodSymbol? InvokeOf(ITypeSymbol? t) => (t == null ? null : Bare(Real(t) ?? t)) is INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } inv } ? inv : null;
    static string Mangle(string blood) => new string(blood.Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_').ToArray()).Trim('_');
    string FnSig(IMethodSymbol inv, SyntaxNode at)
    {
        var pars = inv.Parameters.Select(p => TyDecl(Real(p.Type)!, at)).ToList();
        var ret = inv.ReturnsVoid ? "" : TyDecl(Real(inv.ReturnType)!, at);
        var sig = "SangreFn_" + string.Join("_", pars.Select(Mangle).Append("to").Append(ret == "" ? "void" : Mangle(ret)));
        fnSigs.TryAdd(sig, (pars, ret));
        if (!inv.ReturnsVoid) fnRets.TryAdd(sig, Real(inv.ReturnType)!);
        return sig;
    }

    // A delegate variable that is only ever called is not a value: each call becomes the lambda's expression.
    bool Inlined(ILocalSymbol local)
    {
        if (local.Type.TypeKind != TypeKind.Delegate || local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not VariableDeclaratorSyntax { Initializer.Value: LambdaExpressionSyntax { ExpressionBody: not null } } decl) return false;
        var method = decl.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>();
        return method != null && method.DescendantNodes().OfType<IdentifierNameSyntax>().Where(id => Same2(model.GetSymbolInfo(id).Symbol, local))
            .All(id => id.Parent is InvocationExpressionSyntax call && call.Expression == id);
    }

    bool IsFnValue(SyntaxNode n)
    {
        if (n is not AnonymousFunctionExpressionSyntax)
        {
            if (n is not (IdentifierNameSyntax or MemberAccessExpressionSyntax) || n.Parent is InvocationExpressionSyntax call && call.Expression == n || n.Parent is MemberAccessExpressionSyntax up && up.Name == n) return false;
            if (model.GetSymbolInfo(n).Symbol is not IMethodSymbol) return false;
        }
        if (InvokeOf(model.GetTypeInfo(n).ConvertedType) == null) return false;
        // handed straight to something that is not this program's: LINQ, a View, App.Run have their own ways
        // (list.Add(x => ...) only stores it: there the parameter is a T, not a delegate)
        if (n.Parent is ArgumentSyntax { Parent: BaseArgumentListSyntax list } arg && list.Parent is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax && model.GetSymbolInfo(list.Parent).Symbol is IMethodSymbol taker && !Mine(taker)
            && !(list.Arguments.IndexOf(arg) is var at && at < taker.Parameters.Length && taker.Parameters[at].OriginalDefinition.Type is ITypeParameterSymbol)) return false;
        if (n.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax v } && model.GetDeclaredSymbol(v) is ILocalSymbol local && Inlined(local)) return false;
        return true;
    }

    // The shape of the delegate a call goes to; null when `call` is not a call of a delegate value. "*" inside
    // generic code looked at before its types are known.
    string? FnCall(SyntaxNode call)
    {
        if (call is not InvocationExpressionSyntax inv || model.GetSymbolInfo(inv).Symbol is not IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } m) return null;
        if (inv.Expression is IdentifierNameSyntax id && model.GetSymbolInfo(id).Symbol is ILocalSymbol local && Inlined(local)) return null;
        return m.Parameters.Select(p => p.Type).Append(m.ReturnType).Any(t => Open(t) && Open(Real(t))) ? "*" : FnSig(m, call);
    }

    void FnValues(List<SyntaxNode> all)
    {
        foreach (var n in all.Where(IsFnValue))
        {
            var invoke = InvokeOf(model.GetTypeInfo(n).ConvertedType)!;
            var method = n.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>();
            var owner = n.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { } td ? model.GetDeclaredSymbol(td) : null;
            if (owner is { IsGenericType: true } || method != null && model.GetDeclaredSymbol(method) is { IsGenericMethod: true })
                throw new Unsupported(n, "a lambda kept as a value inside a generic class or method (make it where the types are known and hand it in)");
            if (invoke.Parameters.Any(p => p.RefKind != RefKind.None)) throw new Unsupported(n, "a delegate with ref or out parameters");
            var f = new FnValue { Node = n, Id = fnValues.Count + 1, Sig = FnSig(invoke, n), Invoke = invoke, Owner = owner };
            if (n is not AnonymousFunctionExpressionSyntax)
            {
                f.Group = (IMethodSymbol)model.GetSymbolInfo(n).Symbol!;
                if (f.Group.IsGenericMethod || !Mine(f.Group)) throw new Unsupported(n, "this method as a value (wrap it in a lambda)");
                if (!f.Group.IsStatic)
                {
                    if (n is MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax }) throw new Unsupported(n, "another object's method as a value (write a lambda: x => obj.Method(x))");
                    f.This = true;
                }
            }
            else
            {
                foreach (var id in n.DescendantNodes())
                {
                    if (id is ThisExpressionSyntax or BaseExpressionSyntax) { f.This = true; continue; }
                    if (id is not IdentifierNameSyntax name || model.GetSymbolInfo(name).Symbol is not { } sym) continue;
                    if (sym is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol)
                    {
                        if (!n.Span.Contains(sym.DeclaringSyntaxReferences[0].Span) && !f.Captures.Contains(sym, SymbolEqualityComparer.Default)) f.Captures.Add(sym);
                    }
                    else if (sym is IFieldSymbol or IPropertySymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary } && !sym.IsStatic && sym.ContainingType.TypeKind != TypeKind.Enum
                        && (name.Parent is not MemberAccessExpressionSyntax ma || ma.Expression == name) && name.Parent is not NameEqualsSyntax and not NameColonSyntax
                        && !(name.Parent is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } init && init.Left == name))
                        f.This = true;
                }
                f.Captures = f.Captures.OrderBy(c => c.Name).ToList();
            }
            if (f.This)
            {
                if (owner is not { TypeKind: TypeKind.Class } || method is ConstructorDeclarationSyntax || method == null) throw new Unsupported(n, "a lambda that uses `this` in a struct, a constructor or a field's first value");
                if (!IsShared(owner)) throw Share(n, owner, "a lambda that uses the object it was made in");
            }
            foreach (var cap in f.Captures)
            {
                var type = cap is ILocalSymbol l ? l.Type : ((IParameterSymbol)cap).Type;
                if (IsObj(Bare(type)) && Mine(Bare(type))) { if (!IsShared(type)) throw Share(n, type, $"a lambda holding '{cap.Name}'"); continue; }
                if (cells.ContainsKey(cap)) continue;
                var simple = cap is ILocalSymbol && !IsSeq(type) && !IsDict(type) && InvokeOf(type) == null && cap.DeclaringSyntaxReferences[0].GetSyntax() is VariableDeclaratorSyntax;
                bool Sets(SyntaxNode x) => Touched(x).Any(t => Same2(t.Var, cap))
                    || x is AssignmentExpressionSyntax set && Same2(model.GetSymbolInfo(set.Left).Symbol, cap)
                    || x is PrefixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" } pre && Same2(model.GetSymbolInfo(pre.Operand).Symbol, cap)
                    || x is PostfixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" } post && Same2(model.GetSymbolInfo(post.Operand).Symbol, cap)
                    || x is ArgumentSyntax { RefKindKeyword.Text: "ref" or "out" } byRef && Same2(model.GetSymbolInfo(byRef.Expression).Symbol, cap);
                if (n.DescendantNodes().Any(Sets))
                {
                    if (simple) { Cell(cap, n); continue; }
                    throw new Unsupported(n, $"changing '{cap.Name}' inside a lambda: the lambda has its own copy (keep the value in an object, which lambdas share)");
                }
                var loop = n.Ancestors().TakeWhile(a => a != method).LastOrDefault(a => a is WhileStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or DoStatementSyntax);
                var later = (method?.DescendantNodes() ?? []).Where(x => !n.Span.Contains(x.Span) && (x.SpanStart > n.SpanStart || loop != null && loop.Span.Contains(x.Span)))
                    .FirstOrDefault(x => Sets(x) && x != cap.DeclaringSyntaxReferences[0].GetSyntax() && x is not ForEachStatementSyntax);
                if (later != null && simple) { Cell(cap, n); continue; }
                if (later != null) throw new Unsupported(later, $"changing '{cap.Name}' after a lambda took it: the lambda has its own copy (keep the value in an object, which lambdas share)");
            }
            fnValues.Add(f);
            fnOf[n] = f;
        }
    }

    // A variable that a lambda changes, or that changes after a lambda took it, is one variable for both in C#.
    // It moves into a one-field shared object (as the C# compiler does), and both sides hold that.
    readonly Dictionary<ISymbol, string> cells = new(SymbolEqualityComparer.Default);
    readonly Dictionary<string, ISymbol> cellKinds = [];
    void Cell(ISymbol local, SyntaxNode at)
    {
        var name = "SangreCell_" + Mangle(Ty(Bare(CapType(local)), at)) + (CellOpt(local) ? "_opt" : "");
        cells[local] = name;
        cellKinds.TryAdd(name, local);
        SharedNames.Add(name);
    }
    // known before the method is written: only the written type says it
    static bool CellOpt(ISymbol local) => local.DeclaringSyntaxReferences[0].GetSyntax().Parent is VariableDeclarationSyntax { Type: NullableTypeSyntax };
    void CellStart(VariableDeclaratorSyntax v)
    {
        if (model.GetDeclaredSymbol(v) is not { } declared || !cells.TryGetValue(declared, out var cell)) return;
        if (optLocals.Contains(declared) != CellOpt(declared)) throw new Unsupported(v, $"`var` for '{declared.Name}', which may be null and is used by a lambda (write the type: `string? {declared.Name}`)");
        // from here on the variable lives in its cell
        var first = $"{cell} {{ v: {Id(declared.Name)} }}";
        Line($"let {Id(declared.Name)}_cell: u64 = {(collects ? $"sangre_new_{cell}(mut sangre_heap, {first})" : $"{{ sangre_heap.{cell}.push({first}); sangre_heap.{cell}.len() - 1 }}")}");
        aliases[declared] = CellPlace(declared);
    }
    string CellPlace(ISymbol local) => $"sangre_heap.{cells[local]}[{Id(local.Name)}_cell].v";

    string CapTy(ISymbol cap, SyntaxNode at)
    {
        if (cells.ContainsKey(cap)) return "u64";
        var type = cap is ILocalSymbol l ? l.Type : ((IParameterSymbol)cap).Type;
        return IsOptSym(cap) ? $"Option<{Ty(Bare(type), at)}>" : Ty(Bare(type), at);
    }
    // A captured delegate is kept in a list of one: a record cannot hold a record of its own kind directly.
    bool Boxed(ISymbol cap) => !cells.ContainsKey(cap) && !IsOptSym(cap) && InvokeOf(CapType(cap)) != null;
    // Can a delegate of this shape lead to shared objects (through `this`, a captured object, a captured delegate)?
    bool FnShared(string sig, HashSet<string> seen) => seen.Add(sig) && fnValues.Where(f => f.Sig == sig).Any(f => f.This || f.Captures.Any(c =>
        cells.ContainsKey(c) ? true : InvokeOf(CapType(c)) is { } inner ? FnShared(FnSig(inner, f.Node), seen)
        : Reach("x", IsOptSym(c) ? CapType(c) : Bare(CapType(c)), IsOptSym(c), "h", "", new HashSet<ISymbol>(SymbolEqualityComparer.Default), f.Node) != ""));
    readonly HashSet<string> fnOpen = [];
    ITypeSymbol CapType(ISymbol cap) => cap is ILocalSymbol l ? l.Type : ((IParameterSymbol)cap).Type;
    string HeapArg => SharedNames.Count > 0 ? "mut sangre_heap, " : "";

    // The value of a lambda: its record.
    string FnMake(FnValue f)
    {
        var parts = new List<string> { $"which: {f.Id}" };
        if (f.This) parts.Add($"l{f.Id}_this: this");
        foreach (var cap in f.Captures)
        {
            var held = aliases.TryGetValue(cap, out var place) ? place : Id(cap.Name);
            if (cells.ContainsKey(cap)) { parts.Add($"l{f.Id}_{cap.Name}: {Id(cap.Name)}_cell"); continue; }
            // the lambda's own copy
            var plain = IsShared(CapType(cap)) || Bare(CapType(cap)) is { SpecialType: not (SpecialType.None or SpecialType.System_String) } or { TypeKind: TypeKind.Enum };
            var copy = plain ? "" : ".clone()";
            parts.Add($"l{f.Id}_{cap.Name}: {(Boxed(cap) ? $"[{Atom(held)}{copy}]" : Atom(held) + copy)}");
        }
        return $"{f.Sig} {{ {string.Join(", ", parts)} }}";
    }

    // f(x): through the function of that shape, which finds the lambda.
    string FnInvoke(InvocationExpressionSyntax inv, string sig)
    {
        var m = (IMethodSymbol)model.GetSymbolInfo(inv).Symbol!;
        var target = inv.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Invoke" } ma ? ma.Expression : inv.Expression;
        var fails = fnIo.Contains(sig) || fnThrows.Contains(sig) ? "?" : "";
        var (pars, _) = fnSigs[sig];
        // the function gets the whole heap, so the delegate and the arguments are read first
        var lets = $"let sangre_f: {sig} = {(IsOpt(target) ? Unwrap(OptOf(target), Bare(model.GetTypeInfo(target).Type!), target) : Expr(target))}; ";
        var args = "";
        for (var i = 0; i < inv.ArgumentList.Arguments.Count; i++)
        {
            lets += $"let sangre_x{i}: {pars[i]} = {Stored(inv.ArgumentList.Arguments[i].Expression, IsNullableType(m.Parameters[i].Type))}; ";
            args += $", sangre_x{i}";
        }
        return $"{{ {lets}sangre_call_{sig}({HeapArg}sangre_f{args}){fails} }}";
    }

    // After everything else: the records, the function of each shape, and the lambdas themselves.
    void EmitFns()
    {
        string Row(string sig) => (fnIo.Contains(sig) ? " needs { std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns" + StoreNeed + " }" : "") + FailsRow(fnIo.Contains(sig), fnThrows.Contains(sig));
        var heapPar = SharedNames.Count > 0 ? "mut sangre_heap: SangreHeap, " : "";
        foreach (var (sig, (pars, ret)) in fnSigs.OrderBy(x => x.Key).ToList())
        {
            var mine = fnValues.Where(f => f.Sig == sig).ToList();
            Blood.AppendLine().AppendLine($"pub struct {sig} {{").AppendLine("    which: i32 = 0");
            foreach (var f in mine)
            {
                if (f.This) Blood.AppendLine($"    l{f.Id}_this: u64 = 0u64");
                foreach (var cap in f.Captures)
                    Blood.AppendLine(cells.ContainsKey(cap) ? $"    l{f.Id}_{cap.Name}: u64 = 0u64" : Boxed(cap) ? $"    l{f.Id}_{cap.Name}: Vec<{CapTy(cap, f.Node)}> = Vec.new<{CapTy(cap, f.Node)}>()"
                        : $"    l{f.Id}_{cap.Name}: {CapTy(cap, f.Node)} = {(IsOptSym(cap) ? ".None" : Zero(Bare(CapType(cap)), f.Node))}");
            }
            Blood.AppendLine("}");
            var given = string.Concat(pars.Select((p, i) => $", a{i}: {p}"));
            var fails = fnIo.Contains(sig) || fnThrows.Contains(sig) ? "?" : "";
            Blood.AppendLine().AppendLine($"priv fn sangre_call_{sig}({heapPar}f: {sig}{given}){(ret == "" ? "" : $" -> {ret}")}{Row(sig)} {{");
            foreach (var f in mine)
            {
                var caps = string.Concat((f.This ? new[] { $"f.l{f.Id}_this, " } : []).Concat(f.Captures.Select(c => $"f.l{f.Id}_{c.Name}{(Boxed(c) ? "[0]" : "")}, ")));
                var call = $"sangre_fn{f.Id}({HeapArg}{caps}{string.Join(", ", pars.Select((_, i) => $"a{i}"))}".TrimEnd(' ', ',') + $"){fails}";
                Blood.AppendLine($"    if f.which == {f.Id} {{ {(ret == "" ? $"{call}; return" : $"return {call}")} }}");
            }
            Blood.AppendLine("    assert false"); // a delegate that was never given a lambda: null in C#
            if (ret != "") Blood.AppendLine($"    return {(ret.StartsWith("Option<") ? ".None" : Zero(Real(mine.Count > 0 ? mine[0].Invoke.ReturnType : fnRets[sig])!, model.Nodes.First()))}");
            Blood.AppendLine("}");
        }
        foreach (var f in fnValues)
        {
            var (pars, ret) = fnSigs[f.Sig];
            foreach (var cap in f.Captures) if (cells.ContainsKey(cap)) aliases[cap] = CellPlace(cap); else aliases.Remove(cap);
            running = null; drawing = false; structThis = false; thisType = f.Owner;
            returnsOpt = ret.StartsWith("Option<");
            var lambda = f.Node as AnonymousFunctionExpressionSyntax;
            var names = lambda switch
            {
                SimpleLambdaExpressionSyntax one => [one.Parameter.Identifier.Text],
                ParenthesizedLambdaExpressionSyntax many => many.ParameterList.Parameters.Select(x => x.Identifier.Text).ToList(),
                AnonymousMethodExpressionSyntax old => old.ParameterList?.Parameters.Select(x => x.Identifier.Text).ToList() ?? pars.Select((_, i) => $"sangre_unused{i}").ToList(),
                _ => pars.Select((_, i) => $"a{i}").ToList(),
            };
            var all = (f.This ? new[] { "this: u64" } : []).Concat(f.Captures.Select(c => $"{Id(c.Name)}{(cells.ContainsKey(c) ? "_cell" : "")}: {CapTy(c, f.Node)}")).Concat(pars.Select((p, i) => $"{Id(names[i])}: {p}"));
            Blood.AppendLine();
            Line("@overflow(wrap)");
            Line($"priv fn sangre_fn{f.Id}({heapPar}{string.Join(", ", all)}".TrimEnd(' ', ',') + $"){(ret == "" ? "" : $" -> {ret}")}{Row(f.Sig)} {{");
            depth++;
            if (f.Group is { } group)
            {
                var call = $"{(group.IsStatic ? Id(group.Name) : TakesHeap(group) || IsShared(group.ContainingType) ? $"{TypeName(group.ContainingType)}.{Fn(group)}" : $"this.{Fn(group)}")}({Heap(group, true)}{(group.IsStatic ? "" : TakesHeap(group) || IsShared(group.ContainingType) ? "this, " : "")}{string.Join(", ", names)}".TrimEnd(' ', ',') + $"){(Fails(group) ? "?" : "")}";
                if (group.Parameters.Any(Mut)) throw new Unsupported(f.Node, "a method that changes its arguments as a value");
                Line(ret == "" ? call : $"return {call}");
            }
            else
            {
                var flow = model.SemanticFor(lambda!).AnalyzeDataFlow(lambda!.Body is BlockSyntax b ? b : (ExpressionSyntax)lambda.Body)!;
                for (var i = 0; i < names.Count; i++)
                    if (flow.WrittenInside.Any(w => w is IParameterSymbol && w.Name == names[i] && lambda.Span.Contains(w.DeclaringSyntaxReferences[0].Span)))
                        Line($"let {Id(names[i])}: {pars[i]} = {Id(names[i])}");
                if (lambda.Body is BlockSyntax block) foreach (var st in block.Statements) Stmt(st);
                else
                {
                    var body = (ExpressionSyntax)lambda.Body;
                    Queries(body);
                    Line(ret == "" ? Effect(body) : $"return {Stored(body, returnsOpt)}");
                }
            }
            depth--;
            Line("}");
        }
    }
    readonly Dictionary<string, ITypeSymbol> fnRets = [];

    public void Run()
    {
        var all = model.Nodes.ToList();
        var methods = all.OfType<BaseMethodDeclarationSyntax>().Where(m => m is MethodDeclarationSyntax or ConstructorDeclarationSyntax).ToList();
        IsExe = methods.Any(m => m is MethodDeclarationSyntax { Identifier.Text: "Main" });
        appRun = all.OfType<InvocationExpressionSyntax>().Where(IsAppRun).Select(i => (IMethodSymbol)model.GetSymbolInfo(i).Symbol!).FirstOrDefault();
        IsUi = appRun != null;
        model.Real = Real;
        Instances(all);
        Families(all);
        VirtualInstances();
        FnValues(all);
        Analyze(methods);

        Blood.AppendLine($"// Generated by sangre from {model.Files}. Do not edit.").AppendLine($"namespace {pkg}");
        Bindings.AppendLine("// Generated by sangre. Do not edit.").AppendLine("using System.Runtime.InteropServices;").AppendLine("namespace BloodNative;");
        foreach (var en in all.OfType<EnumDeclarationSyntax>())
            Blood.AppendLine().AppendLine($"@derive(Copy, Eq) pub enum {en.Identifier.Text} {{ {string.Join(", ", en.Members.Select(x => x.Identifier.Text))} }}");
        if (IsUi) Blood.AppendLine().AppendLine($"pub struct SangreMsg {{\n    kind: {appRun!.TypeArguments[1].Name} = {appRun!.TypeArguments[1].Name}.{appRun!.TypeArguments[1].GetMembers().OfType<IFieldSymbol>().First().Name}\n    number: i32 = 0\n    text: str = \"\"\n    change: i32 = 0\n    focus: u64 = 0\n    poll: bool = false\n}}");
        foreach (var td in all.OfType<TypeDeclarationSyntax>())
        {
            var type = model.GetDeclaredSymbol(td)!;
            if (!type.IsGenericType && family.TryGetValue(type, out var fam)) { if (familiesDone.Add(fam)) FamilyStruct(fam); continue; }
            foreach (var inst in type.IsGenericType ? Insts(type) : [])
                if (family.TryGetValue(inst, out var shared) && familiesDone.Add(shared)) { typeArgs.Clear(); FamilyStruct(shared); }
            if (td is not (StructDeclarationSyntax or ClassDeclarationSyntax) || type.IsStatic || IsException(type)) continue;
            if (td is StructDeclarationSyntax && td.Members.Any(x => x is not FieldDeclarationSyntax)) throw new Unsupported(td, "struct members other than fields");
            if (type.Interfaces.Append(type.BaseType).Any(up => up is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) } && !(type.IsGenericType && Mine(up)))) throw new Unsupported(td, "a base class or interface that is not in these files");
            foreach (var inst in Insts(type))
            {
            SetArgs(inst);
            if (family.ContainsKey(inst)) continue; // its fields are in the family's struct
            if (!IsShared(inst) && Inside(type, type)) throw Share(td, inst, $"'{type.Name}' holding a '{type.Name}' directly (put it in a List)");
            var data = Data(type).ToList();
            var copy = td is StructDeclarationSyntax && data.All(f => f.Type.IsValueType && f.Type.SpecialType != SpecialType.None || f.Type.TypeKind == TypeKind.Enum);
            Blood.AppendLine().AppendLine($"{(copy ? "@derive(Copy) " : "")}pub struct {TypeName(type)} {{");
            // The view cannot change the state, but it knows where the caret's line is on screen: it leaves that here
            // for the update, which is the one that can move the keyboard (see Editor and sangre_on).
            if (FollowsCaret && SymbolEqualityComparer.Default.Equals(type, appRun!.TypeArguments[0]))
                Blood.AppendLine("    sangre_seen: Atomic<u64> = Atomic.new(0u64)").AppendLine("    sangre_want: Atomic<u64> = Atomic.new(0u64)");
            foreach (var f in data) Blood.AppendLine($"    {Id(f.Name)}: {TyDecl(f.Type, td)} = {(f.Init != null ? Stored(f.Init, IsNullableType(f.Type)) : IsNullableType(f.Type) ? ".None" : Zero(f.Type, td))}");
            Blood.AppendLine("}");
            }
            typeArgs.Clear();
        }
        if (SharedNames.Count > 0)
        {
            foreach (var (cell, kind) in cellKinds.OrderBy(x => x.Key))
                Blood.AppendLine().AppendLine($"pub struct {cell} {{\n    v: {(CellOpt(kind) ? $"Option<{Ty(Bare(CapType(kind)), all[0])}>" : Ty(Bare(CapType(kind)), all[0]))} = {(CellOpt(kind) ? ".None" : Zero(Bare(CapType(kind)), all[0]))}\n}}");
            var sweep = Sweep(all[0]);
            Blood.AppendLine().AppendLine("pub struct SangreHeap {");
            foreach (var name in SharedNames.Order()) Blood.AppendLine($"    {name}: Vec<{name}> = Vec.new<{name}>()");
            if (collects)
            {
                foreach (var name in SharedNames.Order())
                    Blood.AppendLine($"    sangre_born_{name}: Vec<u64> = Vec.new<u64>()\n    sangre_todo_{name}: Vec<u64> = Vec.new<u64>()\n    sangre_live_{name}: Vec<bool> = Vec.new<bool>()\n    sangre_free_{name}: Vec<u64> = Vec.new<u64>()\n    sangre_nfree_{name}: u64 = 0");
                Blood.AppendLine("    sangre_seq: u64 = 0\n    sangre_made: u64 = 0\n    sangre_limit: u64 = 1000\n    sangre_all: u64 = 0\n    sangre_all_limit: u64 = 1000");
            }
            Blood.AppendLine("}");
            Blood.Append(sweep);
        }
        Dispatchers();
        var seen = new HashSet<string>();
        foreach (var cls in all.OfType<ClassDeclarationSyntax>())
        {
            var type = model.GetDeclaredSymbol(cls)!;
            if (type.IsStatic || !IsExe)
                Bindings.AppendLine($"public static class {cls.Identifier.Text}").AppendLine("{")
                    .AppendLine($"    const string Lib = \"{pkg}\";")
                    .AppendLine("    [DllImport(Lib)] static extern int blood_last_trap_code();")
                    .AppendLine("    [DllImport(Lib)] static extern IntPtr blood_last_trap_msg();")
                    // A trapped Blood call (overflow, divide by zero) returns 0; turn that into an exception.
                    .AppendLine("    static void Check() { var c = blood_last_trap_code(); if (c != 0) throw new InvalidOperationException($\"Blood trap {c}: {Marshal.PtrToStringUTF8(blood_last_trap_msg())}\"); }");
            if (cls.Members.OfType<ConstructorDeclarationSyntax>().Count(c => !c.Modifiers.Any(SyntaxKind.StaticKeyword)) > 1) throw new Unsupported(cls, "more than one constructor");
            foreach (var inst in Insts(type))
            foreach (var member in SetArgs(inst) ? cls.Members : default)
            {
                var sym = model.GetDeclaredSymbol(member is FieldDeclarationSyntax fd ? fd.Declaration.Variables[0] : member);
                if (IsData(sym)) continue;
                switch (member)
                {
                    case MethodDeclarationSyntax { Body: null, ExpressionBody: null }:
                        break; // abstract: the classes below say what it does
                    case MethodDeclarationSyntax m:
                        if (!seen.Add(sym!.IsStatic ? m.Identifier.Text : $"{OwnName(type)}.{m.Identifier.Text}")) throw new Unsupported(m, "overloads or duplicate method names");
                        if (sym is IMethodSymbol { IsGenericMethod: true } generic)
                        {
                            for (var u = 0; u < methodInstances.Count; u++)
                            {
                                var use = methodInstances[u];
                                if (!SymbolEqualityComparer.Default.Equals(use.OriginalDefinition, generic.OriginalDefinition)) continue;
                                if (!methodOwners[u].Any(o => o == null || SymbolEqualityComparer.Default.Equals(o, inst))) continue;
                                SetMethodArgs(use);
                                Method(m);
                            }
                            foreach (var tp in generic.TypeParameters) typeArgs.Remove(tp);
                        }
                        else Method(m);
                        break;
                    case ConstructorDeclarationSyntax c when !sym!.IsStatic:
                        Method(c);
                        break;
                    case PropertyDeclarationSyntax { ExpressionBody: { } body } p when IsComputed(sym):
                        Blood.AppendLine();
                        thisType = type;
                        structThis = false;
                        Line($"priv fn {TypeName(type)}.{Fn(sym!)}({HeapPar(sym, true)}this: {Ty(type, p)}) -> {Ty(((IPropertySymbol)sym!).Type, p)} {{");
                        depth++; Queries(body.Expression); Line($"return {Owned(body.Expression)}"); depth--;
                        Line("}");
                        break;
                    case FieldDeclarationSyntax constants when constants.Modifiers.Any(SyntaxKind.ConstKeyword):
                        break; // a const has no place of its own: its value is written wherever it is used
                    default:
                        throw new Unsupported(member, "this kind of class member");
                }
            }
            typeArgs.Clear();
            if (type.IsStatic || !IsExe) Bindings.AppendLine("}");
        }
        EmitFns();
        foreach (var zero in tupleZeros.Values) Blood.AppendLine().AppendLine(zero);
    }

    // Does `outer` hold a `target` inline, directly or through other objects? A list or array in between is fine.
    bool Inside(INamedTypeSymbol outer, INamedTypeSymbol target, int level = 0) => level < 32 && Data(outer).Any(f =>
        f.Type is INamedTypeSymbol n && Mine(n) && n.TypeKind is TypeKind.Class or TypeKind.Struct && (Same(n, target) || Inside(n, target, level + 1)));

    string Zero(ITypeSymbol t, SyntaxNode at) => t switch
    {
        _ when typeArgs.Count > 0 && Open(t) && !Open(Real(t)) => Zero(Real(t)!, at),
        _ when IsShared(t) => "0u64", // slot 0 of each heap is a blank object: what a field holds before it is given one
        INamedTypeSymbol { TypeKind: TypeKind.Delegate, DelegateInvokeMethod: { } invoke } => $"{FnSig(invoke, at)} {{}}",
        INamedTypeSymbol { IsTupleType: true } tuple => TupleZero(tuple, at),
        INamedTypeSymbol { TypeKind: TypeKind.Enum } e when Mine(e) => $"{e.Name}.{e.GetMembers().OfType<IFieldSymbol>().First().Name}",
        _ when IsDict(t) => $"std.OrderedMap.new{DictArgs(t, at)}()",
        _ when IsBuilder(t) => "\"\"",
        _ when IsSeq(t) => "[]", // ponytail: an unset list or array field is empty where C# has null
        INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface, SpecialType: SpecialType.None } o when Mine(o) => $"{TypeName(o)} {{}}", // and an unset object is an empty one
        _ => t.SpecialType switch
        {
            SpecialType.System_String => "\"\"", SpecialType.System_Boolean => "false",
            SpecialType.System_Single or SpecialType.System_Double => "0.0",
            SpecialType.None => throw new Unsupported(at, $"a default value for '{t}'"),
            _ => "0",
        },
    };

    // Which methods print, which parameters are changed in place, and which methods change their own object: all spread along calls.
    // ---- Inheritance and interfaces. Blood has no objects that stand for "any Shape", so every group of classes
    // joined by a base class or an interface (a family) is ONE Blood struct: all their fields, and `sangre_type`
    // saying which class the object is. A virtual or interface call goes to a generated function that looks at it.
    // ponytail: an object carries the fields of its whole family; split the struct when that costs too much.
    // Keyed by closed types (Shape, ListStack<int>); a lookup with ListStack<T> finds the one being written.
    Dictionary<ISymbol, string>? familyMap;
    Dictionary<ISymbol, int>? tagMap;
    Dictionary<ISymbol, string> family => familyMap ??= new(new AsReal(Real));
    Dictionary<ISymbol, int> tags => tagMap ??= new(new AsReal(Real));
    readonly List<List<IMethodSymbol>> slots = [];     // methods that answer the same virtual or interface call
    readonly List<INamedTypeSymbol> familyTypes = [];
    readonly HashSet<string> familiesDone = [];

    string TypeName(ITypeSymbol t) => family.TryGetValue(t, out var f) ? f : OwnName(t);
    // The class's own name, also inside a family: Circle, ListStack_i32.
    string OwnName(ITypeSymbol t)
    {
        if (Real(t) is not INamedTypeSymbol { IsGenericType: true } g || !Mine(g)) return t.Name;
        var at = g.DeclaringSyntaxReferences[0].GetSyntax();
        return g.Name + "_" + string.Join("_", g.TypeArguments.Select(a => new string(Ty(a, at).Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_').ToArray()).Trim('_')));
    }
    string Fn(ISymbol member, string? name = null) => family.ContainsKey(member.ContainingType) ? $"{OwnName(member.ContainingType)}_{name ?? member.Name}" : Id(name ?? member.Name);
    bool IsDispatched(IMethodSymbol m) => !m.IsStatic && family.ContainsKey(m.ContainingType) && (m.IsVirtual || m.IsAbstract || m.IsOverride || m.ContainingType.TypeKind == TypeKind.Interface);
    // The method as its class has it once T is known: ListStack<T>.Push inside ListStack<int> is ListStack<int>.Push.
    IMethodSymbol Closed(IMethodSymbol m)
    {
        m = m.ConstructedFrom;
        return Open(m.ContainingType) && Real(m.ContainingType) is INamedTypeSymbol real && !Open(real)
            ? real.GetMembers(m.Name).OfType<IMethodSymbol>().First(x => SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, m.OriginalDefinition)) : m;
    }
    IMethodSymbol SlotRoot(IMethodSymbol m) { m = Closed(m); while (m.OverriddenMethod is { } over && Mine(over)) m = over.ConstructedFrom; return m; }
    string Dispatcher(IMethodSymbol m) => $"{OwnName(SlotRoot(m).ContainingType)}_{SlotRoot(m).Name}_any";
    static bool IsA(ITypeSymbol t, ITypeSymbol wanted) => Derives(t, wanted) || t.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, wanted));
    IEnumerable<INamedTypeSymbol> Concrete(string fam) => familyTypes.Where(t => family[t] == fam && tags.ContainsKey(t));

    // The method that runs when `root` is called on an object of class `t`.
    IMethodSymbol? Implementation(INamedTypeSymbol t, IMethodSymbol root)
    {
        var first = root.ContainingType.TypeKind == TypeKind.Interface ? t.FindImplementationForInterfaceMember(root) as IMethodSymbol : Derives(t, root.ContainingType) ? root : null;
        if (first == null) return null;
        for (INamedTypeSymbol? at = t; at != null; at = at.BaseType)
            foreach (var m in at.GetMembers(first.Name).OfType<IMethodSymbol>())
                for (var up = m; up != null; up = up.OverriddenMethod)
                    if (SymbolEqualityComparer.Default.Equals(up, first)) return m.IsAbstract ? null : m;
        return null;
    }

    // `shape is Circle c` on a shared object: c is the same number, and the heap says what class it is.
    string SharedAs(ExpressionSyntax subject, SingleVariableDesignationSyntax named, ITypeSymbol wanted)
    {
        var held = $"sangre_is{hoists++}";
        Line($"let {held}: u64 = {Expr(subject)}");
        aliases[model.GetDeclaredSymbol(named)!] = held;
        return TagTest($"sangre_heap.{TypeName(wanted)}[{held}]", wanted);
    }

    string TagTest(string value, ITypeSymbol wanted)
    {
        wanted = Real(wanted)!;
        var hits = familyTypes.Where(t => tags.ContainsKey(t) && IsA(t, wanted)).Select(t => $"{value}.sangre_type == {tags[t]}").ToList();
        return hits.Count == 0 ? "false" : hits.Count == 1 ? hits[0] : $"({string.Join(" || ", hits)})";
    }

    void Families(List<SyntaxNode> all)
    {
        var types = all.OfType<TypeDeclarationSyntax>().Where(t => t is ClassDeclarationSyntax or InterfaceDeclarationSyntax)
            .Select(t => model.GetDeclaredSymbol(t)!).Where(t => !t.IsStatic && !IsException(t) && !t.IsGenericType)
            .Concat(instances.Where(t => t.TypeKind is TypeKind.Class or TypeKind.Interface)) // a generic class joins once for each use: ListStack<int>, ListStack<string>
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToList();
        var parent = types.ToDictionary<INamedTypeSymbol, ISymbol, ISymbol>(t => t, t => t, SymbolEqualityComparer.Default);
        ISymbol Find(ISymbol x) { while (!SymbolEqualityComparer.Default.Equals(parent[x], x)) x = parent[x]; return x; }
        foreach (var t in types)
            foreach (var up in t.Interfaces.Cast<INamedTypeSymbol?>().Append(t.BaseType).Where(u => u != null && parent.ContainsKey(u)))
                parent[Find(t)] = Find(up!);
        foreach (var group in types.GroupBy(Find, SymbolEqualityComparer.Default).Where(g => g.Count() > 1 || g.Any(t => t.TypeKind == TypeKind.Interface)))
        {
            var next = 1;
            foreach (var t in group)
            {
                family[t] = OwnName(group.First());
                familyTypes.Add(t);
                if (t.TypeKind == TypeKind.Class && !t.IsAbstract) tags[t] = next++;
                foreach (var p in t.GetMembers().OfType<IPropertySymbol>().Where(p => p.IsVirtual || p.IsAbstract && t.TypeKind == TypeKind.Class || p.IsOverride))
                    throw new Unsupported(p.DeclaringSyntaxReferences[0].GetSyntax(), "virtual and abstract properties (use a method, or a plain property)");
            }
        }
        foreach (var group in familyTypes.GroupBy(t => family[t]))
            foreach (var same in group.SelectMany(t => t.GetMembers().Where(m => !m.IsImplicitlyDeclared && (IsData(m) || m is IPropertySymbol && t.TypeKind == TypeKind.Interface)))
                .GroupBy(m => m.Name).Where(g => g.Select(m => m is IFieldSymbol f ? f.Type : ((IPropertySymbol)m).Type).Distinct<ITypeSymbol>(SymbolEqualityComparer.IncludeNullability).Count() > 1))
                clashes.Add((group.Key, same.Key));
        // One slot per virtual call: the root declaration, its overrides, and the interface methods they answer.
        var slotOf = new Dictionary<ISymbol, List<IMethodSymbol>>(SymbolEqualityComparer.Default);
        void Join(IMethodSymbol a, IMethodSymbol b)
        {
            var la = slotOf.TryGetValue(a, out var x) ? x : slotOf[a] = [a];
            var lb = slotOf.TryGetValue(b, out var y) ? y : slotOf[b] = [b];
            if (la == lb) return;
            la.AddRange(lb);
            foreach (var m in lb) slotOf[m] = la;
        }
        foreach (var t in familyTypes)
        {
            foreach (var m in t.GetMembers().OfType<IMethodSymbol>().Where(m => m.MethodKind == MethodKind.Ordinary && IsDispatched(m))) Join(m, SlotRoot(m));
            if (t.TypeKind != TypeKind.Class) continue;
            foreach (var asked in t.AllInterfaces.Where(i => family.ContainsKey(i)).SelectMany(i => i.GetMembers()))
            {
                var answer = t.FindImplementationForInterfaceMember(asked);
                if (asked is IMethodSymbol { MethodKind: MethodKind.Ordinary } im && answer is IMethodSymbol with) { Join(im, with); Join(im, SlotRoot(with)); }
                else if (asked is IPropertySymbol && answer is IPropertySymbol held && !IsAuto(held))
                    throw new Unsupported(held.DeclaringSyntaxReferences[0].GetSyntax(), $"'{held.Name}' answering an interface property with code (make it a plain `{{ get; set; }}` property)");
            }
        }
        slots.AddRange(slotOf.Values.Distinct());
    }

    // The members of a family struct: every field of every class in it, once.
    void FamilyStruct(string fam)
    {
        var fields = new Dictionary<string, string>();
        Blood.AppendLine().AppendLine($"pub struct {fam} {{").AppendLine("    sangre_type: i32 = 0");
        foreach (var t in familyTypes.Where(t => family[t] == fam))
        {
            var at = t.DeclaringSyntaxReferences[0].GetSyntax();
            var members = t.TypeKind == TypeKind.Interface
                ? t.GetMembers().OfType<IPropertySymbol>().Select(p => (Field(p), p.Type))
                : Data(t).Select(f => (f.Name, f.Type));
            foreach (var (name, type) in members)
            {
                if (Bare(type) is INamedTypeSymbol inner && family.TryGetValue(inner, out var same) && same == fam && !IsShared(inner))
                    throw Share(at, inner, $"'{t.Name}' holding a '{inner.Name}' directly (put it in a List)");
                var blood = TyDecl(type, at);
                if (fields.TryGetValue(name, out var other) && other != blood)
                    throw new Unsupported(at, $"'{name}' with two different types in classes that share a base class or an interface");
                if (fields.TryAdd(name, blood)) Blood.AppendLine($"    {Id(name)}: {blood} = {(IsNullableType(type) ? ".None" : Zero(type, at))}");
            }
        }
        Blood.AppendLine("}");
    }

    // `new Circle { ... }` and the start of a constructor: the fields the class and its base classes set.
    string Literal(INamedTypeSymbol type, Dictionary<string, string> set)
    {
        if (!family.ContainsKey(type)) return TypeName(type) + (set.Count == 0 ? " {}" : $" {{ {string.Join(", ", set.Select(x => $"{x.Key}: {x.Value}"))} }}");
        var all = new Dictionary<string, string> { ["sangre_type"] = tags.TryGetValue(type, out var tag) ? $"{tag}" : "0" };
        var chain = new List<INamedTypeSymbol>();
        for (var t = (INamedTypeSymbol)Real(type)!; t != null && Mine(t); t = t.BaseType) chain.Insert(0, t);
        // the first values are written in the classes' own words: there T is what this object has for it
        var outside = typeArgs.ToList();
        foreach (var t in chain)
            for (var i = 0; i < t.TypeArguments.Length; i++) typeArgs[t.OriginalDefinition.TypeParameters[i]] = t.TypeArguments[i];
        foreach (var t in chain)
            foreach (var f in Data(t).Where(f => f.Init != null)) all[Id(f.Name)] = Stored(f.Init!, IsNullableType(f.Type));
        typeArgs.Clear();
        foreach (var (k, v) in outside) typeArgs[k] = v;
        foreach (var x in set) all[x.Key] = x.Value;
        return $"{family[type]} {{ {string.Join(", ", all.Select(x => $"{x.Key}: {x.Value}"))} }}";
    }

    // The function behind a virtual or interface call: it looks at the class of the object and calls that class's method.
    void Dispatchers()
    {
        foreach (var slot in slots)
        {
            var root = SlotRoot(slot.FirstOrDefault(m => m.ContainingType.TypeKind == TypeKind.Interface) ?? slot[0]);
            foreach (var entry in slot.Where(m => SymbolEqualityComparer.Default.Equals(SlotRoot(m), m)))
            foreach (var use in entry.IsGenericMethod ? methodInstances.Where(u => ByDefinition.It.Equals(u, entry)).ToList() : [entry])
            {
                var gen = Gen(use); // a generic method: one of these for each use, Pick_i32, Pick_str
                if (entry.IsGenericMethod) for (var k = 0; k < use.TypeArguments.Length; k++) typeArgs[entry.TypeParameters[k]] = use.TypeArguments[k];
                var fam = family[entry.ContainingType];
                var at = entry.DeclaringSyntaxReferences[0].GetSyntax();
                var pars = string.Concat(entry.Parameters.Select(p => $", {(Mut(p) ? "mut " : "")}{Id(p.Name)}: {TyDecl(p.Type, at)}"));
                var args = string.Join(", ", entry.Parameters.Select(p => $"{(Mut(p) ? "mut " : "")}{Id(p.Name)}"));
                var onHeap = SharedNames.Contains(fam);
                var fx = (io.Contains(entry) ? " needs { std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns" + StoreNeed + " }" : "") + FailsRow(io.Contains(entry), throws.Contains(entry));
                Blood.AppendLine();
                Line($"priv fn {fam}.{Dispatcher(entry)}{gen}({HeapPar(entry, true)}{(mutThis.Contains(entry) && !onHeap ? "mut " : "")}this: {(onHeap ? "u64" : fam)}{pars}){(entry.ReturnsVoid ? "" : $" -> {TyDecl(entry.ReturnType, at)}")}{fx} {{");
                foreach (var t in Concrete(fam))
                    if (Implementation(t, entry) is { } impl)
                        Line($"    if {(onHeap ? $"sangre_heap.{fam}[this]" : "this")}.sangre_type == {tags[t]} {{ {(entry.ReturnsVoid ? "" : "return ")}{(onHeap ? $"{fam}.{Fn(impl, impl.Name + gen)}({Heap(impl, true)}this{(args == "" ? "" : ", ")}" : $"this.{Fn(impl, impl.Name + gen)}({Heap(impl, args != "")}")}{args}){(Fails(impl) ? "?" : "")}{(entry.ReturnsVoid ? "; return" : "")} }}");
                Line("    assert false"); // an object of no class: a field that was never set
                if (!entry.ReturnsVoid) Line($"    return {(IsNullableType(entry.ReturnType) ? ".None" : Zero(entry.ReturnType, at))}");
                Line("}");
                foreach (var tp in entry.TypeParameters) typeArgs.Remove(tp);
            }
        }
    }

    void Analyze(List<BaseMethodDeclarationSyntax> methods)
    {
        // `ref` parameters and views are written through by definition.
        foreach (var m in methods)
            foreach (var p in model.GetDeclaredSymbol(m)!.Parameters)
                if (p.RefKind == RefKind.Ref || IsView(p.Type)) mutParams.Add(p);
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var m in methods)
            {
                var self = model.GetDeclaredSymbol(m)!;
                foreach (var node in m.DescendantNodes())
                {
                    foreach (var (v, isThis) in Touched(node).ToList())
                    {
                        // A struct parameter is a copy in C#; only arrays, lists and objects are changed for the caller too.
                        if (v is IParameterSymbol p && (IsSeq(p.Type) || IsObj(p.Type) || IsDict(p.Type) || IsBuilder(p.Type))) changed |= mutParams.Add(p);
                        if (isThis && self is { IsStatic: false, MethodKind: MethodKind.Ordinary }) changed |= mutThis.Add(self);
                    }
                    if (FnCall(node) is { } shape && FnDoes(fnIo, shape)) changed |= io.Add(self);
                    if (node is InvocationExpressionSyntax inv && (IsConsole(inv) || IsFile(inv))) changed |= io.Add(self);
                    else if (node is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax && model.GetSymbolInfo(node).Symbol is IMethodSymbol callee && io.Contains(callee)) changed |= io.Add(self);
                }
                if (((SyntaxNode?)m.Body ?? m.ExpressionBody) is { } code && Raises(code).Thrown) changed |= throws.Add(self);
            }
            // A lambda does what its body does; calling a delegate can do what any lambda of that shape does.
            foreach (var f in fnValues)
            {
                var does = f.Group != null ? (io.Contains(f.Group), throws.Contains(f.Group)) : Raises(((AnonymousFunctionExpressionSyntax)f.Node).Body);
                if (does.Item1) changed |= fnIo.Add(f.Sig);
                if (does.Item2) changed |= fnThrows.Add(f.Sig);
            }
            // Every method that can answer one virtual call has the same shape: what one changes or raises, all do.
            foreach (var slot in slots)
            {
                if (slot.Any(mutThis.Contains)) foreach (var m in slot) changed |= mutThis.Add(m);
                if (slot.Any(io.Contains)) foreach (var m in slot) changed |= io.Add(m);
                if (slot.Any(throws.Contains)) foreach (var m in slot) changed |= throws.Add(m);
                for (var i = 0; i < slot[0].Parameters.Length; i++)
                    if (slot.Any(m => i < m.Parameters.Length && mutParams.Contains(m.Parameters[i])))
                        foreach (var m in slot.Where(m => i < m.Parameters.Length)) changed |= mutParams.Add(m.Parameters[i]);
            }
        }
    }

    void Method(BaseMethodDeclarationSyntax m)
    {
        var sym = model.GetDeclaredSymbol(m)!;
        if (IsException(sym.ContainingType)) return;
        hoisted.Clear(); hoistedOpt.Clear(); // a generic method is written once for each use: nothing is kept from the last time
        var ctor = m as ConstructorDeclarationSyntax;
        var owner = TypeName(sym.ContainingType);
        if (ctor is { Initializer: { } other } && other.ThisOrBaseKeyword.Text != "base") throw new Unsupported(m, "a constructor that calls another constructor of its own class");
        if (ctor != null && m.DescendantNodes().OfType<ReturnStatementSyntax>().Any()) throw new Unsupported(m, "return inside a constructor");
        foreach (var p in sym.Parameters) if (p.RefKind is not (RefKind.None or RefKind.Ref)) throw new Unsupported(m, "out/in parameters");

        drawing = sym.Parameters.Any(p => IsView(p.Type));
        thisType = sym.ContainingType;
        structThis = ctor != null;
        var name = ctor != null ? "create" : sym.Name + Gen(sym);
        var isMain = sym.Name == "Main" && sym.IsStatic && ctor == null;
        running = sym;
        if (isMain && OnlyMain != null && sym.ContainingType.Name != OnlyMain) return;
        var exported = !IsExe && sym.IsStatic && ctor == null && sym.DeclaredAccessibility == Accessibility.Public;
        if (isMain && !sym.ReturnsVoid) throw new Unsupported(m, "a Main that returns a value");
        if (exported && io.Contains(sym)) throw new Unsupported(m, "console output from a library function");
        if (exported && throws.Contains(sym)) throw new Unsupported(m, "an exception that can leave a public library function (catch it inside)");
        if (drawing && throws.Contains(sym)) throw new Unsupported(m, "a drawing method that can throw (do the work in the update method)");
        if (exported && (sym.Parameters.Any(p => p.RefKind != RefKind.None) || sym.Parameters.Select(p => p.Type).Where(x => !IsSpan(x)).Append(sym.ReturnType).Any(x => x.SpecialType is SpecialType.None or SpecialType.System_String)))
            throw new Unsupported(m, "anything but numbers and bool in the signature of a public library function");
        if (isMain && IsUi) { UiMain((MethodDeclarationSyntax)m); return; }

        Blood.AppendLine();
        Line("@overflow(wrap)"); // C# integer arithmetic wraps by default
        if (isMain)
        {
            Line("pub fn main() fails { std.sys.IoError } {");
            depth++;
            Line(Served != null ? "provide { std.sys.Host, std.tasks.PoolTasks } {" : "provide { std.sys.Host } {");
            depth++;
            if (Served != null) { Line("provide { SangreEnv.AtStart(SANGRE_ENV_AT_START) } {"); depth++; }
            if (UsesStore)
            {
                // The store is opened once and stays open while the program runs.
                Line("let sangre_folder: str = sangre_store_folder()");
                Line("let sangre_opened = sangre_store_open(sangre_folder)");
                Line("provide { SangreDb.Live(move sangre_opened, sangre_folder) } {");
                depth++;
            }
            if (sym.Parameters.Length == 1) Line($"let {Id(sym.Parameters[0].Name)}: Vec<str> = std.os.args()");
            if (SharedNames.Count > 0) NewHeap();
            if (throws.Contains(sym)) { Line("try {"); depth++; }
        }
        else
        {
            var pars = string.Join(", ", sym.Parameters.Select(p => $"{(Mut(p) ? "mut " : "")}{Id(p.Name)}: {TyDecl(p.Type, m)}"));
            if (!sym.IsStatic && ctor == null) pars = $"{(mutThis.Contains(sym) && !IsShared(sym.ContainingType) ? "mut " : "")}this: {Ty(sym.ContainingType, m)}{(pars == "" ? "" : ", ")}{pars}";
            pars = HeapPar(sym, pars != "") + pars;
            if (!sym.IsStatic) name = $"{owner}.{Fn(sym, name)}";
            var ret = ctor != null ? $" -> {owner}" : sym.ReturnsVoid ? "" : $" -> {TyDecl(sym.ReturnType, m)}";
            returnsOpt = !sym.ReturnsVoid && ctor == null && IsNullableType(sym.ReturnType);
            var fx = (io.Contains(sym) ? " needs { std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns" + StoreNeed + " }" : ImageNeed(sym)) + FailsRow(io.Contains(sym), throws.Contains(sym));
            Line($"{(exported ? $"@export(\"{name}\") pub" : "priv")} fn {(sym.IsStatic ? Id(name) : name)}({pars}){ret}{fx} {{");
            depth++;
            if (exported && Heapy(sym)) NewHeap();
            else if (CanSweep && !HeapLocal(sym) && m.DescendantNodes().Any(n => n is WhileStatementSyntax or ForStatementSyntax or ForEachStatementSyntax)) Line("let sangre_mark: u64 = sangre_heap.sangre_seq");
            // Drawing works on its own copy of the heap (Blood hands the state to it read-only), so it may make
            // objects; what it would change in the state is gone after the frame. The plain cases are refused.
            if (drawing && Writes(sym))
            {
                bool OfState(ExpressionSyntax x) => Unparen(x) switch
                {
                    MemberAccessExpressionSyntax ma => OfState(ma.Expression),
                    ElementAccessExpressionSyntax el => OfState(el.Expression),
                    IdentifierNameSyntax id => model.GetSymbolInfo(id).Symbol is IParameterSymbol p && !IsView(p.Type) && SymbolEqualityComparer.Default.Equals(p.ContainingSymbol, sym),
                    _ => false,
                };
                foreach (var n in m.DescendantNodes())
                    if (n is AssignmentExpressionSyntax { Left: MemberAccessExpressionSyntax or ElementAccessExpressionSyntax } set && OfState(set.Left)
                        || n is PrefixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" } pre && OfState(pre.Operand) && Unparen(pre.Operand) is not IdentifierNameSyntax
                        || n is PostfixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" } post && OfState(post.Operand) && Unparen(post.Operand) is not IdentifierNameSyntax
                        || n is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax call } && Mutators.Contains(call.Name.Identifier.Text) && OfState(call.Expression) && !IsView(model.GetTypeInfo(call.Expression).Type))
                        throw new Unsupported(n, "changing the state while drawing (do it in the update method)");
            }
            // Blood parameters are read-only; C# ones are plain locals. Shadow the ones that get assigned.
            var flow = m.Body != null ? model.AnalyzeDataFlow(m.Body)! : model.AnalyzeDataFlow(m.ExpressionBody!.Expression)!;
            foreach (var p in sym.Parameters.Where(p => flow.WrittenInside.Contains(p) && !Mut(p)))
            {
                if (!IsShared(p.Type) && (IsSeq(p.Type) || IsObj(p.Type) || IsDict(p.Type))) throw new Unsupported(m, $"assigning a new array, list, dictionary or object to parameter '{p.Name}'");
                Line($"let {Id(p.Name)}: {TyDecl(p.Type, m)} = {Id(p.Name)}{(IsString(p.Type) || p.Type.TypeKind == TypeKind.Struct && p.Type.SpecialType == SpecialType.None ? ".clone()" : "")}");
            }
        }
        if (ctor != null)
        {
            // A base class with a constructor of its own builds the object first; this class then says what it is.
            var up = sym.ContainingType.BaseType;
            var baseCtor = up != null && Mine(up) ? up.InstanceConstructors.FirstOrDefault(c => !c.IsImplicitlyDeclared) : null;
            if (baseCtor != null)
            {
                var given = ctor.Initializer != null ? Args(baseCtor, ctor.Initializer.ArgumentList) : "";
                given = Heap(baseCtor, given != "") + given;
                Line($"let this: {owner} = {owner}.{Fn(baseCtor, "create")}({given}){(Fails(baseCtor) ? "?" : "")}");
                Line($"this.sangre_type = {(tags.TryGetValue(sym.ContainingType, out var tag) ? tag : 0)}");
                foreach (var f in Data(sym.ContainingType).Where(f => f.Init != null)) Line($"this.{Id(f.Name)} = {Stored(f.Init!, IsNullableType(f.Type))}");
            }
            else Line($"let this: {owner} = {Literal(sym.ContainingType, [])}");
        }
        if (m.Body != null) foreach (var s in m.Body.Statements) Stmt(s);
        else
        {
            Queries(m.ExpressionBody!.Expression);
            Line(sym.ReturnsVoid || ctor != null ? Effect(m.ExpressionBody!.Expression) : $"return {Stored(m.ExpressionBody!.Expression, returnsOpt)}");
        }
        if (ctor != null) Line("return this");
        if (isMain && throws.Contains(sym))
        {
            // An exception nobody caught: the message .NET prints, and its exit code.
            depth--;
            Line("} catch {");
            Line("    SangreError { kind, message } => {");
            Line("        std.sys.Stdio.eprintln(\"Unhandled exception. System.${kind}: ${message}\")");
            Line("        std.sys.Process.exit(134u8)");
            Line("    }");
            if (Raises((SyntaxNode?)m.Body ?? m.ExpressionBody!).Io) Line("    _ => ?");
            Line("}");
        }
        if (isMain && UsesStore) { depth--; Line("}"); }
        if (isMain && Served != null) { depth--; Line("}"); }
        if (isMain) { depth--; Line("}"); }
        depth--;
        Line("}");

        if (!exported) return;
        Exports.Add(name);
        string Cs(ITypeSymbol t) => t.ToDisplayString();
        string U1(ITypeSymbol t, string target) => t.SpecialType == SpecialType.System_Boolean ? $"[{target}MarshalAs(UnmanagedType.U1)] " : "";
        var csPars = string.Join(", ", sym.Parameters.Select(p => $"{U1(p.Type, "")}{Cs(p.Type)} {p.Name}"));
        var plain = string.Join(", ", sym.Parameters.Select(p => $"{Cs(p.Type)} {p.Name}"));
        var argList = string.Join(", ", sym.Parameters.Select(p => p.Name));
        Bindings.AppendLine($"    [DllImport(Lib, EntryPoint = \"{name}\")] {U1(sym.ReturnType, "return: ")}static extern {Cs(sym.ReturnType)} {name}__({csPars});");
        Bindings.AppendLine(sym.ReturnsVoid
            ? $"    public static void {name}({plain}) {{ {name}__({argList}); Check(); }}"
            : $"    public static {Cs(sym.ReturnType)} {name}({plain}) {{ var r = {name}__({argList}); Check(); return r; }}");
    }

    static string FailsRow(bool io, bool thrown) => io || thrown ? $" fails {{ {(io ? "std.sys.IoError" : "")}{(io && thrown ? ", " : "")}{(thrown ? "SangreError" : "")} }}" : "";
    bool Fails(ISymbol s) => io.Contains(s) || throws.Contains(s);

    // Main of a UI program is exactly one App.Run(title, width, height, state, draw, update).
    void UiMain(MethodDeclarationSyntax m)
    {
        // An Http.Local line before App.Run is gone by now: LocalHttp left an empty block in its place.
        var call = m.Body?.Statements.Where(x => x is not BlockSyntax { Statements.Count: 0 }).ToList() is [ExpressionStatementSyntax { Expression: InvocationExpressionSyntax only }] ? only : m.ExpressionBody?.Expression as InvocationExpressionSyntax;
        if (call == null || !IsAppRun(call)) throw new Unsupported(m, "anything in Main besides a single App.Run(...) call in a UI program");
        var a = call.ArgumentList.Arguments.Select(x => x.Expression).ToList();
        string Size(ExpressionSyntax e) => model.GetConstantValue(e) is { HasValue: true, Value: int n } ? $"{n}.0" : throw new Unsupported(e, "a window size that is not a constant");
        if (a[4] is not IdentifierNameSyntax draw || a[5] is not IdentifierNameSyntax update) throw new Unsupported(call, "anything but method names for draw and update");
        string state = appRun!.TypeArguments[0].Name, msg = "SangreMsg";
        var handler = (IMethodSymbol)model.GetSymbolInfo(update).Symbol!;
        // With shared objects the window keeps two things: the heap and the state.
        var heaped = SharedNames.Count > 0;
        var stateType = appRun!.TypeArguments[0];
        var st = heaped ? "sangre_app.state" : "s";
        var stObj = IsShared(stateType) ? $"sangre_app.heap.{TypeName(stateType)}[sangre_app.state]" : st;
        var stPar = heaped ? "sangre_app: SangreApp" : $"s: {state}";
        string HeapOf(ISymbol fn) => !TakesHeap(fn) ? "" : Writes(fn) ? "mut sangre_app.heap, " : "sangre_app.heap, ";
        if (heaped) Blood.AppendLine().AppendLine($"pub struct SangreApp {{\n    heap: SangreHeap = SangreHeap {{}}\n    state: {Ty(stateType, m)} = {Zero(stateType, m)}\n}}");
        var handle = $"{Id(update.Identifier.Text)}({HeapOf(handler)}{(IsShared(stateType) ? "" : "mut ")}{st}, msg.kind{(handler.Parameters.Length == 3 ? ", msg" : "")})";
        Blood.AppendLine();
        if (Terminal && a.Count > 8) throw new Unsupported(call, "a message every so often, in a terminal");
        if (Terminal && UsesImages) throw new Unsupported(call, "pictures in a terminal");
        Line($"priv fn sangre_draw({stPar}, mut v: {(Terminal ? "tui" : "ui")}.View<{msg}>){(UsesImages ? " needs { SangreImages }" : "")} {{");
        // Layout.Edge: content reaches the window's edges, as a tool with docked panels wants.
        if (io.Contains(model.GetSymbolInfo(a[4]).Symbol!)) throw new Unsupported(a[4], "a drawing method that reads files, folders or the environment; do that in the update method and keep the result in the state");
        var edge = a.Count > 6 && a[6].ToString().EndsWith("Edge");
        if (Terminal) Line($"    v.col(tui.Box {{ width: .Fill, height: .Fill, padding: .all({(edge ? 0 : 1)}), gap: {(edge ? 0 : 1)} }}) {{ mut v =>");
        else
        {
        Line($"    let root = v.style(ui.Style {{ pad: ui.Insets.all({(edge ? "0.0" : "24.0")}){(edge ? ", bg: .Some(ui.Color.from_rgb(0x161618u32, 1.0))" : "")} }})");
        Line($"    v.col(\"root\", ui.Box {{ h: .Fill, gap: {(edge ? "0.0" : "12.0")}, style: root }}) {{ mut v =>");
        }
        var drawn = model.GetSymbolInfo(a[4]).Symbol!;
        if (Writes(drawn)) Line("        let sangre_heap: SangreHeap = sangre_app.heap.clone()"); // ponytail: a copy each frame; fine for thousands of objects
        Line($"        {Id(draw.Identifier.Text)}({(Writes(drawn) ? "mut sangre_heap, " : HeapOf(drawn))}{st}, mut v)");
        Line("    }");
        Line("}");
        Blood.AppendLine();
        var onNeeds = io.Contains(handler) ? "std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns" + StoreNeed : "";
        Line($"priv fn sangre_on(mut {stPar}, move msg: {msg}{(Terminal ? "" : $", mut cmds: ui.Cmds<{msg}>")}){(onNeeds != "" ? $" needs {{ {onNeeds} }}" : "")} {{");
        // A handler that reads or writes files gets the file service here; a file error leaves the state as it was.
        if (!Terminal) Line("    if msg.focus != 0 { cmds.focus(ui.Id { bits: msg.focus }) }"); // an Editor asks for the caret to follow
        if (FollowsCaret)
        {
            // After each message the window is drawn again, and the drawing says where the caret's line went. A moment
            // later this asks for it. ponytail: one timer message per message; ask the kit for "focus after draw" instead.
            Line("    if msg.poll {");
            Line($"        let want: u64 = {stObj}.sangre_want.load(.SeqCst)");
            Line($"        if want != 0 {{ {stObj}.sangre_want.store(0u64, .SeqCst); cmds.focus(ui.Id {{ bits: want }}) }}");
            Line("        return");
            Line("    }");
            Line($"    cmds.after(std.time.millis(30), {msg} {{ poll: true }})");
        }
        // An exception that leaves the handler is dropped too. ponytail: show it somewhere once the kit has a place for it.
        Line(Fails(handler) ? $"    try {{ {handle}? }} catch {{ {(io.Contains(handler) ? "std.sys.IoError { .. } => {}" : "")}{(io.Contains(handler) && throws.Contains(handler) ? ", " : "")}{(throws.Contains(handler) ? "SangreError { .. } => {}" : "")} }}" : $"    {handle}");
        // After each message nothing but the state holds objects: what the state does not reach is freed.
        if (collects && Reach("sangre_app.state", stateType, false, "sangre_app.heap", "        ", new HashSet<ISymbol>(SymbolEqualityComparer.Default), m) is { } roots)
        {
            Line("    if sangre_app.heap.sangre_all >= sangre_app.heap.sangre_all_limit {");
            Blood.Append(roots);
            Line("        sangre_sweep(mut sangre_app.heap, 0u64)");
            Line("    }");
        }
        Line("}");
        Blood.AppendLine();
        // The window's loop: Blood's ui.app.run, with two things added. A message sent every so often (the last two
        // arguments of App.Run), and pictures loaded before a frame is drawn.
        var hostRow = "std.sys.Stdio, std.sys.Fs, std.sys.Process, std.sys.Env, std.sys.Clock, std.sys.Net, std.sys.Poll, std.sys.Random, std.sys.TlsRoots, std.sys.Dns" + StoreNeed;
        var windowState = heaped ? "SangreApp" : Ty(stateType, m);
        Blood.AppendLine();
        if (Terminal)
        {
            // In a terminal Blood's tui.run is the loop. Around the program's state sits the text field that has the
            // keyboard: tui sends a key that no control took to one place, and that place has to know whose it is.
            var needs = onNeeds != "" ? $" needs {{ {onNeeds} }}" : "";
            Line($"pub struct SangreTerm {{\n    app: {windowState}\n    field: {msg} = {msg} {{}}\n    typing: bool = false\n    caret: u64 = 0\n    scroll: u32 = 0\n    scrolled: u32 = 0\n}}");
            Blood.AppendLine();
            // ponytail: a field puts its message on itself only while it has the keyboard, marked with `poll`; the
            // last one drawn is the one typed into. Keys are per
            // call site (as on the desktop), so a drawing method called twice must not hold a field: both would type.
            Line($"priv fn sangre_term_draw(mut t: SangreTerm, mut v: tui.View<{msg}>) {{");
            Line("    sangre_draw(t.app, mut v)");
            // ponytail: one offset for the window, given to every Scroll and put back to the top when another Scroll
            // takes the place (a list, then a form). Two Scrolls side by side move together; each needs its own then.
            Line("    let drawn: u64 = v.decl.scrolls.len()");
            Line("    if drawn > 0 {");
            Line("        if v.decl.scrolls[drawn - 1].node != t.scrolled { t.scroll = 0; t.scrolled = v.decl.scrolls[drawn - 1].node }");
            Line("        let each: u64 = 0");
            Line("        let most: u32 = sangre_term_rows(v.decl, t.scrolled)");
            Line("        let room: u32 = if v.rows > 4u16 { v.rows.to_u32() - 4 } else { 0u32 }");
            Line("        t.scroll = if most <= room { 0u32 } else if t.scroll > most - room { most - room } else { t.scroll }");
            Line("        while each < drawn { v.decl.scrolls[each].offset_y = t.scroll; each += 1 }");
            Line("    }");
            Line("    t.typing = false");
            Line("    let at: u64 = 0");
            Line("    while at < v.msgs.len() {");
            Line("        if v.msgs[at].poll {");
            Line("            if v.msgs[at].kind != t.field.kind || v.msgs[at].number != t.field.number { t.caret = 0 }   // another field: its caret starts at the end");
            Line("            t.field = v.msgs[at].clone(); t.typing = true");
            Line("        }");
            Line("        at += 1");
            Line("    }");
            // The field with the keyboard was drawn with its caret at the end; it goes back by the letters after it. A
            // Secret shows one star a letter, so its end is not the text's own width.
            Line("    if t.typing && t.caret > 0 {");
            Line("        let slot: u64 = 0");
            Line("        while slot < v.decl.inputs.len() {");
            Line("            if v.decl.inputs[slot].id == v.focused && !v.decl.inputs[slot].is_placeholder {");
            Line("                let cut: u64 = sangre_term_caret(t.field.text, t.caret)");
            Line("                let plain: bool = v.decl.inputs[slot].cursor_col == t.field.text.str_width().to_u32()");
            Line("                v.decl.inputs[slot].cursor_col = if plain { t.field.text[0..cut].str_width().to_u32() } else { sangre_term_letters(t.field.text[0..cut]).to_u32() }");
            Line("            }");
            Line("            slot += 1");
            Line("        }");
            Line("    }");
            Line("}");
            Blood.AppendLine();
            Line($"priv fn sangre_term_on(mut t: SangreTerm, move msg: {msg}) -> tui.Action{needs} {{");
            Line("    if msg.poll { return .None }   // a click on the field itself: it takes the keyboard, nothing is typed");
            Line("    sangre_on(mut t.app, move msg)");
            Line("    return .Redraw");
            Line("}");
            Blood.AppendLine();
            Line($"priv fn sangre_term_key(mut t: SangreTerm, ev: terminal.Event, bytes: [u8]) -> tui.Action{needs} {{");
            Line("    let moved: i32 = sangre_term_scrolled(ev)");
            Line("    if moved != 0 {");
            Line("        t.scroll = if moved < 0 { if t.scroll < (0 - moved).to_u32() { 0u32 } else { t.scroll - (0 - moved).to_u32() } } else { t.scroll + moved.to_u32() }");
            Line("        return .Redraw");
            Line("    }");
            Line("    if !t.typing { return .None }");
            Line("    let (typed, caret) = sangre_term_typed(t.field.text, t.caret, ev, bytes)");
            Line("    let stayed: bool = caret == t.caret");
            Line("    t.caret = caret");
            Line("    let .Some(text) = typed else { return if stayed { .None } else { .Redraw } }");
            Line($"    sangre_on(mut t.app, {msg} {{ kind: t.field.kind, number: t.field.number, text: move text }})");
            Line("    return .Redraw");
            Line("}");
            Blood.AppendLine();
            Line($"priv fn sangre_window(title: str, w: f32, h: f32, move state: {windowState}) -> u8 needs {{ std.os.Libc, std.os.ExitCleanup, terminal.HostSys, terminal.TermWakeCtlSys, {(onNeeds != "" ? onNeeds : "std.sys.Env")} }} {{");
            Line("    let config = tui.RunConfig { title: sangre_term_safe(title) }");
            Line($"    let rt = tui.Runtime.new<{msg}>(80, 24, ui.tokens.Theme.Dark, terminal.caps_from_env(), config)");
            Line("    let wake = terminal.WakeChannel.open()");
            Line("    defer terminal.WakeChannel.close(move wake)");
            Line($"    let inbox = std.sync.Channel.new<{msg}>(16)");
            Line("    defer std.sync.Channel.release(inbox)");
            Line("    let t = SangreTerm { app: move state }");
            Line("    let status = tui.run(");
            Line("        mut rt, mut t, config, wake, inbox,");
            Line("        { mut t, mut v => sangre_term_draw(mut t, mut v) },");
            Line("        { mut t, move msg => sangre_term_on(mut t, move msg) },");
            Line("        { mut t, ev, bytes => sangre_term_key(mut t, ev, bytes) },");
            Line("    )");
            Line("    return if status == 0 { 0u8 } else { 1u8 }");
            Line("}");
            goto main;   // the window's own loop below is the desktop's
        }
        Line($"priv fn sangre_window(title: str, w: f32, h: f32, move state: {windowState}) -> u8 needs {{ ui.WindowHost{(io.Count > 0 || UsesImages ? ", " + hostRow : "")}{(UsesImages ? ", SangreImages" : "")} }} {{");
        Line($"    let r = ui.app.Runner.open<ui.app.Main, {msg}>()");
        Line("    defer r.close()");
        Line("    let s = move state");
        Line("    let opened = false");
        Line("    let clean = true");
        Line("    defer { if !clean { r.abort_turn() } }");
        Line("    while !r.should_exit() {");
        Line("        clean = false");
        Line("        r.sh.clear()");
        Line("        r.sh.window(ui.app.MAIN, title, w, h)");
        if (a.Count > 8) { Line($"        let sangre_every: i32 = {Expr(a[8])}"); Line($"        r.sh.every(\"sangre\", std.time.millis(sangre_every.to_i64()), {Msg(a[7])})"); }
        Line("        r.reconcile_windows()");
        Line("        if !opened {");
        Line("            if !r.is_open(ui.app.MAIN) { clean = true; return 2u8 }");
        Line("            opened = true");
        Line("        }");
        Line("        let pump = r.begin_pre_shell()");
        Line("        loop {");
        Line("            match move pump {");
        Line("                .Done => {");
        Line("                    if r.is_post_route() { break }");
        Line("                    if r.check_quit_after_step() { clean = true; return 0u8 }");
        Line("                    let qp = r.maybe_queue_quit()");
        Line("                    if !(qp is .Done) {");
        Line("                        pump = move qp");
        Line("                        continue");
        Line("                    }");
        Line("                    r.reconcile_wakes()");
        Line("                    r.begin_post_route()");
        Line("                    pump = r.poll_and_begin_route()");
        Line("                }");
        Line("                .Draw { slot } => {");
        Line("                    let again = false");
        Line("                    let leased = r.take_slot(slot)");
        Line("                    if move leased is .Some(lw) {");
        Line("                        defer r.restore_slot(slot, move lw)");
        if (UsesImages) Line("                        let _ = sangre_images_load(mut lw.sh)");
        Line("                        sangre_draw(s, mut lw.session.scene.draft)");
        if (UsesImages) Line("                        again = SangreImages.waiting().len() > 0");
        Line("                    }");
        Line("                    if again { r.invalidate_all() }");
        Line("                    pump = r.after_draw()");
        Line("                }");
        Line("                .On { slot, msg } => {");
        Line("                    let sink = r.begin_on_any(slot)");
        Line("                    sangre_on(mut s, move msg, mut sink)");
        Line("                    pump = r.end_on_any(slot, move sink)");
        Line("                }");
        Line("                .ShellChange { .. } => {");
        Line("                    pump = .Done");
        Line("                }");
        Line("            }");
        Line("        }");
        Line("        clean = true");
        Line("    }");
        Line("    return 0u8");
        Line("}");
        main:
        Blood.AppendLine();
        Line($"pub fn main() -> u8{FailsRow(io.Count > 0, throws.Count > 0)} {{");
        Line(Terminal ? "    provide { std.sys.Host, std.os.Libc, std.os.ExitCleanup, terminal.HostSys, terminal.TermWakeCtlSys } {"
            : io.Count > 0 || UsesImages ? $"    provide {{ ui.WindowHost, std.sys.Host{(UsesImages ? ", SangreImages.Live" : "")} }} {{" : "    provide { ui.WindowHost } {");
        if (UsesStore) { Line("    let sangre_folder: str = sangre_store_folder()"); Line("    let sangre_opened = sangre_store_open(sangre_folder)"); Line("    provide { SangreDb.Live(move sangre_opened, sangre_folder) } {"); }
        if (heaped)
        {
            depth += 2; NewHeap(); Line($"let sangre_state: {Ty(stateType, m)} = {Expr(a[3])}"); depth -= 2;
        }
        Line($"        sangre_window({Str(a[0])}, {Size(a[1])}, {Size(a[2])}, {(heaped ? "SangreApp { heap: sangre_heap, state: sangre_state }" : Expr(a[3]))})");
        if (UsesStore) Line("    }");
        Line("    }");
        Line("}");
        (WebTitle, WebState) = (model.GetConstantValue(a[0]) is { HasValue: true, Value: string named } ? named : "Sangre", windowState);
        // The browser target (--target web) builds a window that asks nothing of the machine it runs on.
        WebWhyNot = UsesStore ? "it keeps a store" : UsesImages ? "it shows pictures" : "";
        if (WebWhyNot == "")
        {
            // The state the window starts with, for a host other than sangre_window.
            Blood.AppendLine();
            Line($"priv fn sangre_first() -> {windowState}{(io.Count > 0 ? " needs { " + hostRow + " }" : "")}{FailsRow(io.Count > 0, throws.Count > 0)} {{");
            depth += 1;
            if (heaped) { NewHeap(); Line($"let sangre_state: {Ty(stateType, m)} = {Expr(a[3])}"); Line("return SangreApp { heap: sangre_heap, state: sangre_state }"); }
            else Line($"return {Expr(a[3])}");
            depth -= 1;
            Line("}");
        }
    }

    // A call on a Sangre.View: one Blood ui call. ponytail: keys are per call site, so a widget
    // created inside a loop shares one key; give loops their own keyed rows when that matters.
    // A window whose Editor has a caret line: the keyboard follows that line when the program moves it (a jump to an error).
    bool FollowsCaret => IsUi && model.Nodes.OfType<InvocationExpressionSyntax>().Any(i => i.ArgumentList.Arguments.Count >= 7 && i.Expression is MemberAccessExpressionSyntax { Name.Identifier.Text: "Editor" });

    // What a Card, Row or other container holds: `x => { ... }`, or one control as `x => x.Label("...")`.
    void Inside(SimpleLambdaExpressionSyntax group, string name)
    {
        if (group.Block is { } block) Body(block);
        else if (group.ExpressionBody is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax one } call && IsView(model.GetTypeInfo(one.Expression).Type))
        {
            depth++;
            ViewCall(one, call);
            depth--;
        }
        else throw new Unsupported(group, $"anything but `x => {{ ... }}` or one control, `x => x.Label(...)`, as the body of a {name}");
    }

    void ViewCall(MemberAccessExpressionSyntax ma, InvocationExpressionSyntax inv)
    {
        var v = Expr(ma.Expression);
        var a = inv.ArgumentList.Arguments.Select(x => x.Expression).ToList();
        var key = $"\"k{keys++}{string.Concat(loopKeys.Select(k => $".${{{k}}}"))}\"";
        var name = ma.Name.Identifier.Text;
        void Group(int bodyAt, string open)
        {
            if (a[bodyAt] is not SimpleLambdaExpressionSyntax group) throw new Unsupported(inv, $"anything but `x => {{ ... }}` as the body of a {name}");
            Line($"{open} {{ mut {Id(group.Parameter.Identifier.Text)} =>");
            Inside(group, name);
            Line("}");
        }
        string Pt(ExpressionSyntax size) => model.GetConstantValue(size) is { HasValue: true, Value: int n } ? $"{n}.0" : $"{Atom(Expr(size))}.to_f32()";
        string Kind(int at) => a.Count > at ? Member(a[at]) : "Primary";
        bool IsInt(int at) => a.Count > at && model.GetTypeInfo(a[at]).ConvertedType?.SpecialType == SpecialType.System_Int32;
        void Text(string style) => Line($"{v}.text({key}, {Str(a[0])}, {v}.style({style}))");
        // A value of one of the face's own enums (Kind, Tone): only the member name crosses over.
        string Member(ExpressionSyntax e) => model.GetSymbolInfo(e).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } f ? f.Name : throw new Unsupported(e, "anything but a named value here, such as Kind.Danger");
        string C(string hex) => $"ui.Color.from_rgb(0x{hex}u32, 1.0)";
        string Tone(ExpressionSyntax e) => C(Member(e) switch { "Accent" => "5aa2ff", "Ok" => "4fd38a", "Warn" => "e2b55a", "Danger" => "f0626a", _ => "8d8d98" });
        if (Terminal)
        {
            // The same controls in whole cells. Every text goes through tui's own cleaning: what a server sends must
            // not reach the terminal as commands. Colours are the tone; sizes in points mean nothing here.
            string Hue(ExpressionSyntax e) => $"ui.tokens.PackedColor.hex(0x{Member(e) switch { "Accent" => "5aa2ff", "Ok" => "4fd38a", "Warn" => "e2b55a", "Danger" => "f0626a", _ => "8d8d98" }}u32)";
            // A size in points as whole cells: a cell is about 8 points wide and 18 tall.
            string Cells(ExpressionSyntax size, int points) => model.GetConstantValue(size) is { HasValue: true, Value: int n } ? $"{Math.Max(1, n / points)}" : $"({Atom(Expr(size))} / {points}).to_u16()";
            void Words(string options) => Line($"{v}.text_untrusted({Str(a[0])}{(options == "" ? "" : $", tui.TextOptions {{ {options} }}")})");
            void Fill(int bodyAt, string open, bool row)
            {
                if (a[bodyAt] is not SimpleLambdaExpressionSyntax group) throw new Unsupported(inv, $"anything but `x => {{ ... }}` as the body of a {name}");
                Line($"{open} {{ mut {Id(group.Parameter.Identifier.Text)} =>");
                termRows.Push(row);
                Inside(group, name);
                termRows.Pop();
                Line("}");
            }
            switch (name)
            {
                case "Label" or "Code": Words(""); break;
                case "Title" or "Hero": Words("bold: true"); break;
                case "Muted": Words("dim: true"); break;
                case "Badge": Line($"{v}.badge(sangre_term_safe({Str(a[0])}), tui.Style {{ foreground: {Hue(a[1])} }})"); break;
                case "Divider": Line($"{v}.divider()"); break;
                case "Space": Line(termRows.Peek() ? $"{v}.spacer(.Fill, .Hug)" : $"{v}.spacer(.Hug, .Fill)"); break;
                case "Button":
                    var kind = Kind(IsInt(2) ? 3 : 2);
                    Line($"{v}.button({key}, sangre_term_safe({Str(a[0])}), {Msg(a[1], IsInt(2) ? $", number: {Expr(a[2])}" : "")}, tui.ButtonOptions {{ {(kind == "Primary" ? "emphasis: .Primary" : kind == "Danger" ? "foreground: ui.tokens.PackedColor.hex(0xf0626au32)" : "")} }})");
                    break;
                // A row that takes the keyboard and a click. ponytail: an Item's icon and indent are left out.
                case "Item":
                    var at = a.Count == 7 ? 2 : 0;
                    Line($"{v}.row_keyed({key}, tui.Box {{ width: .Fill, focusable: true, selected: {Expr(a[at + 1])} }}) {{ mut sangre_item =>");
                    Line($"    sangre_item.text_untrusted({Str(a[at])}, tui.TextOptions {{ reverse: {Expr(a[at + 1])} }})");
                    Line("}");
                    Line($"{v}.on_click({Msg(a[at + 2], $", number: {Expr(a[at + 3])}")})");
                    break;
                case "Switch" or "Checkbox":
                    Line($"{v}.button({key}, sangre_term_tick({Str(a[0])}, {Expr(a[1])}), {Msg(a[2], a.Count > 3 ? $", number: {Expr(a[3])}" : "")})");
                    break;
                case "Field" or "Secret":
                    var held = $"sangre_held{keys++}";
                    Line($"let {held}: str = {Str(a[1])}");
                    // The box around it keeps its three rows when the column is full; an input alone is pressed flat.
                    Line($"{v}.col(tui.Box {{ width: .Fill, min_height: 3 }}) {{ mut sangre_in =>");
                    Line($"    sangre_in.input_box({key}, if {held}.len() == 0 {{ sangre_term_safe({Str(a[0])}) }} else {{ {(name == "Secret" ? $"sangre_stars({held})" : $"sangre_term_safe({held})")} }}, tui.InputOptions {{ is_placeholder: {held}.len() == 0, cursor_col: {held}.str_width().to_u32(), border: .Rounded }})");
                    Line($"    if sangre_in.last_focused() {{ sangre_in.on_click({Msg(a[2], $", text: {held}.clone(), poll: true" + (a.Count > 3 ? $", number: {Expr(a[3])}" : ""))}) }}");
                    Line("}");
                    break;
                case "Callout":
                    Line($"{v}.col(tui.Box {{ width: .Fill, border: .LeftThick, border_color: {Hue(a[0])}, padding: tui.Insets {{ left: 1 }} }}) {{ mut sangre_note =>");
                    Line($"    sangre_note.text_untrusted({Str(a[1])}, tui.TextOptions {{ bold: true, foreground: {Hue(a[0])} }})");
                    Line($"    sangre_note.text_untrusted({Str(a[2])})");
                    Line("}");
                    break;
                case "Card":
                    if (a[2] is not SimpleLambdaExpressionSyntax card) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Card");
                    var inCard = Id(card.Parameter.Identifier.Text);
                    Line($"tui.kit.card(mut {v}, {key}, tui.Box {{ width: .Fill }}) {{ mut {inCard} =>");
                    foreach (var (words, options) in new[] { (a[0], "bold: true"), (a[1], "dim: true") })
                        if (model.GetConstantValue(words) is not { HasValue: true, Value: "" }) Line($"    if {Str(words)}.len() > 0 {{ {inCard}.text_untrusted({Str(words)}, tui.TextOptions {{ {options} }}) }}");
                    termRows.Push(false);
                    Inside(card, name);
                    termRows.Pop();
                    Line("}");
                    break;
                case "Tabs":
                    var (tabs, tab) = ($"sangre_tabs{keys}", $"sangre_tab{keys++}");
                    Line($"let {tabs} = {Expr(a[0])}");
                    Line($"{v}.row(tui.Box {{ width: .Fill, gap: 1 }}) {{ mut sangre_row =>");
                    Line($"    let {tab}: u64 = 0");
                    Line($"    while {tab} < {tabs}.len() {{");
                    Line($"        sangre_row.button({key[..^1]}.${{{tab}}}\", sangre_term_safe({tabs}[{tab}]), {Msg(a[2], $", number: {tab}.to_i32()")}, tui.ButtonOptions {{ emphasis: if {tab} == {Atom(Expr(a[1]))}.to_u64() {{ .Primary }} else {{ .Secondary }} }})");
                    Line($"        {tab} += 1");
                    Line("    }");
                    Line("}");
                    break;
                // Inside a Scroll a Page is as tall as what it holds; filling would press it into the part that shows.
                case "Page": Fill(0, $"{v}.col(tui.Box {{ width: .Fill, height: {(termScrolls > 0 ? ".Hug" : ".Fill")}, padding: .all(1), gap: 1 }})", false); break;
                // ponytail: what does not fit below is cut; scrolling needs a place kept for each list and keys to move it.
                case "Scroll": termScrolls++; Fill(a.Count - 1, $"{v}.scroll({key}, tui.Scroll {{ width: .Fill, height: {(a.Count == 2 ? $".Fixed {{ cells: {Cells(a[0], 18)} }}" : ".Fill")}, scrollbar: true }})", false); termScrolls--; break;
                case "Split": Fill(a.Count - 1, $"{v}.row(tui.Box {{ width: .Fill, height: .Fill, gap: {(a.Count > 1 ? 0 : 1)} }})", true); break;
                case "Fill": Fill(0, $"{v}.col(tui.Box {{ width: .Fill, height: .Fill }})", false); break;
                case "Panel": Fill(1, $"{v}.col(tui.Box {{ width: .Fixed {{ cells: {Cells(a[0], 8)} }}, height: .Fill, border: .Rounded, padding: tui.Insets {{ left: 1, right: 1 }} }})", false); break;
                // The pieces of a tool window: strips, docked columns, table rows, a property grid.
                case "Bar": Fill(0, $"{v}.row(tui.Box {{ width: .Fill, gap: 1 }})", true); break;
                case "Tool":
                    Line($"{v}.button({key}, sangre_term_safe({Str(a[0])}), {Msg(a[1], IsInt(2) ? $", number: {Expr(a[2])}" : "")}, tui.ButtonOptions {{ {(a.Count > 2 && !IsInt(2) ? $"foreground: {Hue(a[2])}" : "")} }})");
                    break;
                case "Pane" or "Layers": Fill(0, $"{v}.col(tui.Box {{ width: .Fill, height: .Fill }})", false); break;
                case "Dock": Fill(1, $"{v}.col(tui.Box {{ width: .Fixed {{ cells: {Cells(a[0], 8)} }}, height: .Fill, padding: tui.Insets {{ right: 1 }} }})", false); break;
                case "Header": Words("bold: true, reverse: true, width: .Fill"); break;
                case "Status": Words("reverse: true, width: .Fill"); break;
                case "Category": Words("bold: true, underline: true"); break;
                case "Property" when a.Count == 2:
                    Line($"{v}.row(tui.Box {{ width: .Fill, gap: 1 }}) {{ mut sangre_pair =>");
                    Line($"    sangre_pair.text_untrusted({Str(a[0])}, tui.TextOptions {{ dim: true, width: .Fixed {{ cells: 22 }} }})");
                    Line($"    sangre_pair.text_untrusted({Str(a[1])}, tui.TextOptions {{ width: .Fill }})");
                    Line("}");
                    break;
                // One row of a table: each text in its width, the last takes the rest. With a message it takes the
                // keyboard and a click.
                case "Cells":
                    var (termCells, termWidths, termCell) = ($"sangre_cells{keys}", $"sangre_widths{keys}", $"sangre_cell{keys++}");
                    var termPressed = a.Count >= 4;   // (texts, widths, msg, number) or (texts, widths, header, msg, number)
                    Line($"let {termCells}: Vec<str> = {Expr(a[0])}");
                    Line($"let {termWidths}: Vec<i32> = {Expr(a[1])}");
                    Line($"{v}.row_keyed({key}, tui.Box {{ width: .Fill, gap: 1, focusable: {(termPressed ? "true" : "false")} }}) {{ mut sangre_row =>");
                    Line($"    let {termCell}: u64 = 0");
                    Line($"    while {termCell} < {termCells}.len() {{");
                    Line($"        sangre_row.text_untrusted({termCells}[{termCell}], tui.TextOptions {{ bold: {(a.Count is 3 or 5 ? Expr(a[2]) : "false")}, width: if {termCell} < {termWidths}.len() {{ .Fixed {{ cells: sangre_term_cells({termWidths}[{termCell}]) }} }} else {{ .Fill }} }})");
                    Line($"        {termCell} += 1");
                    Line("    }");
                    Line("}");
                    if (termPressed) Line($"{v}.on_click({Msg(a[^2], $", number: {Expr(a[^1])}")})");
                    break;
                // ponytail: the list opens in place, below its button, and pushes the rest down; no floating list.
                case "Select":
                    var (termOptions, termOption, termChosen) = ($"sangre_options{keys}", $"sangre_option{keys}", $"sangre_chosen{keys++}");
                    var termMore = a.Count > 6;
                    Line($"let {termOptions}: Vec<str> = {Expr(a[1])}");
                    Line($"let {termChosen}: i32 = {Expr(a[2])}");
                    Line($"{v}.row_keyed({key}, tui.Box {{ width: .Fill, focusable: true }}) {{ mut sangre_row =>");
                    Line($"    sangre_row.text(sangre_term_select({Str(a[0])}, if {termChosen} >= 0 && {termChosen}.to_u64() < {termOptions}.len() {{ {termOptions}[{termChosen}.to_u64()] }} else {{ \"\" }}, {Expr(a[3])}), tui.TextOptions {{ width: .Fill }})");
                    Line("}");
                    Line($"{v}.on_click({Msg(a[4], termMore ? $", number: {Expr(a[6])}" : "")})");
                    Line($"if {Expr(a[3])} {{");
                    Line($"    let {termOption}: u64 = 0");
                    Line($"    while {termOption} < {termOptions}.len() {{");
                    Line($"        {v}.row_keyed({key[..^1]}.${{{termOption}}}\", tui.Box {{ width: .Fill, focusable: true, padding: tui.Insets {{ left: 2 }} }}) {{ mut sangre_row =>");
                    Line($"            sangre_row.text(sangre_term_tick({termOptions}[{termOption}], {termOption}.to_i32() == {termChosen}), tui.TextOptions {{ width: .Fill }})");
                    Line("        }");
                    Line($"        {v}.on_click({Msg(a[5], $", number: {termOption}.to_i32()" + (termMore ? $", change: {Expr(a[6])}" : ""))})");
                    Line($"        {termOption} += 1");
                    Line("    }");
                    Line("}");
                    break;
                // A question over everything else: the keyboard stays inside it while it is open.
                case "Dialog":
                    if (a[3] is not SimpleLambdaExpressionSyntax termAsked) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Dialog");
                    Line($"if {Expr(a[0])} {{");
                    Line($"    tui.kit.modal(mut {v}, {key}, sangre_term_safe({Str(a[1])}), tui.Overlay {{ width: .Fixed {{ cells: 52 }}, border: .Rounded, padding: .all(1), gap: 1 }}) {{ mut {Id(termAsked.Parameter.Identifier.Text)} =>");
                    depth++; termRows.Push(false); Inside(termAsked, name); termRows.Pop(); depth--;
                    Line("    }");
                    Line("}");
                    break;
                case "Row": Fill(0, $"{v}.row(tui.Box {{ width: .Fill, gap: 1 }})", true); break;
                case "Column": Fill(0, $"{v}.col(tui.Box {{ width: .Fill }})", false); break;
                default: throw new Unsupported(inv, $"View.{name} in a terminal");
            }
            return;
        }
        switch (name)
        {
            case "Label": Line($"{v}.label({Str(a[0])})"); break;
            case "Title": Text("ui.Style.plain().with_font(ui.Font.sized(22.0, ui.FACE_SEMIBOLD))"); break;
            case "Hero": Text("ui.Style.plain().with_font(ui.Font.sized(56.0, ui.FACE_SEMIBOLD))"); break;
            case "Muted": Text("ui.Style { opacity: 0.6, font: ui.Font.sized(12.0, ui.FACE_REGULAR) }"); break;
            case "Badge": Line($"ui.kit.badge(mut {v}, {key}, {Str(a[0])}, .{Member(a[1])}, .Dark)"); break;
            case "Progress": Line($"ui.kit.progress_bar(mut {v}, {key}, {Atom(Expr(a[0]))}.to_f32(), {Pt(a[1])}, .Dark)"); break;
            case "Divider": Line($"ui.kit.divider_h(mut {v}, {key}, .Dark)"); break;
            case "Image": Line($"{v}.image({key}, ui.Size {{ w: {Pt(a[1])}, h: {Pt(a[2])} }}, SangreImages.id({Expr(a[0])}))"); break;
            case "Avatar": Line($"sangre_avatar(mut {v}, {key}, {Expr(a[0])}, {Expr(a[1])}, {Pt(a[2])})"); break;
            case "Space": Line($"{v}.space()"); break;
            case "Button":
                Line($"ui.kit.button(mut {v}, {key}, {Str(a[0])}, ui.kit.ButtonStyle {{ kind: .{Kind(IsInt(2) ? 3 : 2)} }}, .Dark, {Msg(a[1], IsInt(2) ? $", number: {Expr(a[2])}" : "")})");
                break;
            case "Item" or "Tab":
                // A clickable row drawn by hand. Item(tone, icon, label, ...) gives the icon its own colour.
                var (rowSt, rowV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                var o = a.Count == 7 ? 2 : 0; // where the label sits
                var picked = Expr(a[o + 1]);
                var indent = a.Count > o + 4 ? $"10.0 + 14.0 * {Pt(a[o + 4])}" : "12.0";
                if (name == "Tab")
                    Line($"let {rowSt} = {v}.style(ui.Style {{ pad: ui.Insets {{ left: 12.0, top: 6.0, right: 12.0, bottom: 6.0 }}, radii: .Some(ui.CornerRadii {{ tl: 6.0, tr: 6.0, br: 0.0, bl: 0.0 }}), bg: if {picked} {{ .Some({C("161618")}) }} else {{ .None }}, hover_bg: .Some({C("2a2a30")}), color: .Some(if {picked} {{ {C("f2f2f5")} }} else {{ {C("9a9aa4")} }}) }})");
                else
                    Line($"let {rowSt} = {v}.style(ui.Style {{ pad: ui.Insets {{ left: {indent}, top: 4.0, right: 12.0, bottom: 4.0 }}, radius: 5.0, bg: if {picked} {{ .Some({C("1f3b5c")}) }} else {{ .None }}, hover_bg: .Some(if {picked} {{ {C("1f3b5c")} }} else {{ {C("26262c")} }}) }})");
                Line($"{v}.row({key}, ui.Box {{ {(name == "Tab" ? "w: .Hug, " : "")}gap: 7.0, align: .Center, style: {rowSt} }}) {{ mut {rowV} =>");
                if (o == 2)
                    Line($"    {rowV}.text(\"i\", {Str(a[1])}, {rowV}.style(ui.Style {{ color: .Some({Tone(a[0])}), font: ui.Font.sized(11.0, ui.FACE_SEMIBOLD) }}))");
                Line($"    {rowV}.text(\"t\", {Str(a[o])}, {rowV}.style(ui.Style {{ inherit_hover: true, font: ui.Font.sized(12.5, ui.FACE_REGULAR){(name == "Tab" ? $", color: .Some(if {picked} {{ {C("f2f2f5")} }} else {{ {C("9a9aa4")} }})" : "")} }}))");
                Line("}");
                Line($"{v}.on_click({Msg(a[o + 2], $", number: {Expr(a[o + 3])}")})");
                break;
            case "Tool":
                // A flat toolbar button. Tool(label, msg, Tone.Ok) colours it, as the green of Start.
                var (toolSt, toolV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                var toolTone = a.Count > 2 && !IsInt(2) ? Tone(a[2]) : C("d6d6dc");
                Line($"let {toolSt} = {v}.style(ui.Style {{ pad: ui.Insets.xy(9.0, 5.0), radius: 5.0, hover_bg: .Some({C("2e2e35")}), pressed_bg: .Some({C("38383f")}) }})");
                Line($"{v}.row({key}, ui.Box {{ w: .Hug, style: {toolSt} }}) {{ mut {toolV} =>");
                Line($"    {toolV}.text(\"t\", {Str(a[0])}, {toolV}.style(ui.Style {{ color: .Some({toolTone}), font: ui.Font.sized(12.5, ui.FACE_REGULAR) }}))");
                Line("}");
                Line($"{v}.on_click({Msg(a[1], IsInt(2) ? $", number: {Expr(a[2])}" : "")})");
                break;
            case "Menu":
                // The row of menu titles (File, Edit, ...). Each title is 54 wide, so the list under title i belongs at
                // left 78 + 54 * i. ponytail: the 78 clears the window buttons of macOS, which sit on the content.
                var menuSt = $"sangre_st{keys}"; var menuV = $"sangre_r{keys++}";
                var titles = a[0] switch
                {
                    ImplicitArrayCreationExpressionSyntax im => im.Initializer.Expressions.ToList(),
                    ArrayCreationExpressionSyntax { Initializer: { } init } => init.Expressions.ToList(),
                    CollectionExpressionSyntax ce => ce.Elements.Select(x => ((ExpressionElementSyntax)x).Expression).ToList(),
                    _ => throw new Unsupported(inv, "Menu without its titles written in place, as new[] { ... }"),
                };
                Line($"let {menuSt} = {v}.style(ui.Style {{ pad: ui.Insets {{ left: 78.0, top: 3.0, right: 8.0, bottom: 1.0 }}, bg: .Some(ui.Color.from_rgb(0x202024u32, 1.0)) }})");
                Line($"{v}.row({key}, ui.Box {{ gap: 0.0, align: .Center, style: {menuSt} }}) {{ mut {menuV} =>");
                for (var t = 0; t < titles.Count; t++)
                {
                    Line($"    let st{t} = {menuV}.style(ui.Style {{ pad: ui.Insets.xy(0.0, 4.0), radius: 5.0, bg: .Some(ui.Color.from_rgb(if {Atom(Expr(a[1]))} == {t} {{ 0x34343cu32 }} else {{ 0x202024u32 }}, 1.0)), hover_bg: .Some(ui.Color.from_rgb(0x2e2e35u32, 1.0)) }})");
                    Line($"    {menuV}.col(\"m{t}\", ui.Box {{ w: .Fixed {{ pt: 54.0 }}, align: .Center, style: st{t} }}) {{ mut m => m.text(\"t\", {Str(titles[t])}, m.style(ui.Style {{ color: .Some(ui.Color.from_rgb(0xd6d6dcu32, 1.0)), font: ui.Font.sized(12.5, ui.FACE_REGULAR) }})) }}");
                    Line($"    {menuV}.on_click({Msg(a[2], $", number: if {Atom(Expr(a[1]))} == {t} {{ -1 }} else {{ {t} }}")})");
                }
                Line("}");
                break;
            case "Popup":
                // A panel that floats over the window at (left, top). A click outside it, or Escape, sends the message.
                var (popSt, popV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                var shut = Msg(a[4], $", number: {Expr(a[5])}");
                Line($"if {Expr(a[0])} {{");
                depth++;
                Line($"let {popSt} = {v}.style(ui.Style {{ overlay: true, blocks_input: true }})");
                Line($"{v}.stack({key}, ui.Box {{ style: {popSt}, w: .Fill, h: .Fill }}) {{ mut {popV} =>");
                depth++;
                Line($"{popV}.key(.Escape, ui.Mods {{}}, {shut})");
                Line($"{popV}.rect(\"backdrop\", ui.Box {{ style: {popV}.style(ui.Style {{ bg: .Some(ui.Color.clear()), pad: ui.Insets.zero() }}), w: .Fill, h: .Fill }})");
                Line($"{popV}.on_click({shut})");
                Line($"{popV}.decorative()");
                Line($"let frame = {popV}.style(ui.Style {{ pad: ui.Insets {{ left: {Pt(a[1])}, top: {Pt(a[2])}, right: 0.0, bottom: 0.0 }} }})");
                Line($"{popV}.col(\"frame\", ui.Box {{ w: .Fill, h: .Fill, style: frame }}) {{ mut f =>");
                depth++;
                Line("let panel = f.style(ui.Style { overlay: true, blocks_input: true, pad: ui.Insets.all(5.0), radius: 9.0, bg: .Some(ui.Color.from_rgb(0x26262bu32, 1.0)), border_w: 1.0, border: .Some(ui.Color.from_rgb(0x3a3a42u32, 1.0)), shadow_blur: 28.0, shadow_dy: 10.0, shadow_alpha: 0.55 })");
                Group(6, $"f.col(\"panel\", ui.Box {{ w: .Fixed {{ pt: {Pt(a[3])} }}, h: .Hug, gap: 0.0, style: panel }})");
                depth--;
                Line("}");
                depth--;
                Line("}");
                depth--;
                Line("}");
                break;
            case "MenuItem":
                // One row of a menu: what it does at the left, its keys at the right.
                var (miSt, miV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                Line($"let {miSt} = {v}.style(ui.Style {{ pad: ui.Insets {{ left: 12.0, top: 5.0, right: 12.0, bottom: 5.0 }}, radius: 5.0, hover_bg: .Some(ui.Color.from_rgb(0x2563c9u32, 1.0)) }})");
                Line($"{v}.row({key}, ui.Box {{ gap: 24.0, style: {miSt} }}) {{ mut {miV} =>");
                Line($"    {miV}.text(\"t\", {Str(a[0])}, {miV}.style(ui.Style.plain().with_font(ui.Font.sized(13.0, ui.FACE_REGULAR))))");
                Line($"    {miV}.space()");
                Line($"    {miV}.text(\"k\", {Str(a[1])}, {miV}.style(ui.Style {{ opacity: 0.6, font: ui.Font.sized(12.0, ui.FACE_REGULAR) }}))");
                Line("}");
                Line($"{v}.on_click({Msg(a[2], a.Count > 3 ? $", number: {Expr(a[3])}" : "")})");
                break;
            case "Shortcut":
                // "Cmd+S", "Cmd+Shift+B", "F5": works wherever the caret is. Cmd is Ctrl outside macOS.
                if (model.GetConstantValue(a[0]) is not { HasValue: true, Value: string chord }) throw new Unsupported(inv, "a Shortcut whose keys are not a constant text");
                var chordParts = chord.Split('+');
                var last = chordParts[^1];
                var mods = string.Join(", ", chordParts[..^1].Select(m => m.ToLowerInvariant() switch
                {
                    "cmd" or "ctrl" => "cmd: true", "shift" => "shift: true", "alt" or "opt" => "opt: true",
                    _ => throw new Unsupported(inv, $"the modifier '{m}' in a Shortcut; use Cmd, Shift or Alt"),
                }));
                var keyIn = last.Length == 1 ? $".Char {{ ch: {(int)char.ToLowerInvariant(last[0])}u32 }}"
                    : last[0] is 'F' or 'f' && int.TryParse(last[1..], out var fn) ? $".F {{ n: {fn}u8 }}"
                    : last is "Enter" or "Escape" or "Tab" or "Space" or "Delete" or "Home" or "End" or "PageUp" or "PageDown" or "Up" or "Down" or "Left" or "Right" ? $".{last}"
                    : throw new Unsupported(inv, $"the key '{last}' in a Shortcut");
                Line($"{v}.key({keyIn}, ui.Mods {{ {mods} }}, {Msg(a[1], a.Count > 2 ? $", number: {Expr(a[2])}" : "")})");
                break;
            case "Header" or "Status" or "Category":
                var (capSt, capV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                var (capBox, capText) = name switch
                {
                    "Status" => ($"pad: ui.Insets.xy(12.0, 4.0), bg: .Some({C("1b62b8")})", $"color: .Some({C("ffffff")}), font: ui.Font.sized(11.5, ui.FACE_REGULAR)"),
                    "Category" => ($"pad: ui.Insets.xy(12.0, 4.0), bg: .Some({C("202024")})", $"color: .Some({C("c8c8d0")}), font: ui.Font.sized(11.5, ui.FACE_SEMIBOLD)"),
                    _ => ("pad: ui.Insets { left: 12.0, top: 9.0, right: 12.0, bottom: 5.0 }", $"color: .Some({C("8d8d98")}), font: ui.Font.sized(11.0, ui.FACE_SEMIBOLD)"),
                };
                Line($"let {capSt} = {v}.style(ui.Style {{ {capBox} }})");
                Line($"{v}.row({key}, ui.Box {{ style: {capSt} }}) {{ mut {capV} =>");
                Line($"    {capV}.text(\"t\", {Str(a[0])}, {capV}.style(ui.Style {{ {capText} }}))");
                Line("}");
                break;
            case "Property":
                var (propSt, propV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                Line($"let {propSt} = {v}.style(ui.Style {{ pad: ui.Insets.xy(12.0, 4.0), hover_bg: .Some({C("222227")}) }})");
                Line($"{v}.row({key}, ui.Box {{ gap: 8.0, style: {propSt} }}) {{ mut {propV} =>");
                Line($"    {propV}.col(\"n\", ui.Box {{ w: .Fixed {{ pt: 96.0 }} }}) {{ mut n => n.text(\"t\", {Str(a[0])}, n.style(ui.Style {{ color: .Some({C("8d8d98")}), font: ui.Font.sized(12.0, ui.FACE_REGULAR) }})) }}");
                // Property(name, value, typed, entered): the value can be typed over; Enter sends `entered`.
                if (a.Count > 2)
                {
                    Line($"    {propV}.field(\"v\", \" \", {Str(a[1])}, ui.FieldSpec {{ h: .Fixed {{ pt: 20.0 }}, font: .Some(ui.Font.sized(12.0, ui.FACE_REGULAR)) }}, |move typed| {Msg(a[2], ", text: typed")})");
                    Line($"    {propV}.on_key(.Enter, ui.Mods {{}}, {Msg(a[3], "")})");
                }
                else Line($"    {propV}.text(\"v\", {Str(a[1])}, {propV}.style(ui.Style {{ color: .Some({C("e4e4ea")}), font: ui.Font.sized(12.0, ui.FACE_REGULAR) }}))");
                Line("}");
                break;
            case "Dock":
                var dockSt = $"sangre_st{keys++}";
                Line($"let {dockSt} = {v}.style(ui.Style {{ bg: .Some(ui.Color.from_rgb(0x1a1a1du32, 1.0)) }})");
                Group(1, $"{v}.col({key}, ui.Box {{ w: .Fixed {{ pt: {Pt(a[0])} }}, h: .Fill, style: {dockSt} }})");
                break;
            case "Page":
                var pageSt = $"sangre_st{keys++}";
                Line($"let {pageSt} = {v}.style(ui.Style {{ pad: ui.Insets.all(16.0) }})");
                Group(0, $"{v}.col({key}, ui.Box {{ h: .Fill, gap: 10.0, style: {pageSt} }})");
                break;
            case "Pane": Group(0, $"{v}.col({key}, ui.Box {{ h: .Fill }})"); break;
            case "Layers": Group(0, $"{v}.stack({key}, ui.Box {{ w: .Fill, h: .Fill }})"); break; // children lie over each other: a page, then its Popups
            case "Bar":
                var barSt = $"sangre_st{keys++}";
                Line($"let {barSt} = {v}.style(ui.Style {{ pad: ui.Insets.xy(8.0, 4.0), bg: .Some(ui.Color.from_rgb(0x202024u32, 1.0)) }})");
                Group(0, $"{v}.row({key}, ui.Box {{ gap: 2.0, align: .Center, style: {barSt} }})");
                break;
            case "Field": Line($"{v}.field({key}, {Str(a[0])}, {Str(a[1])}, ui.FieldSpec {{}}, |move typed| {Msg(a[2], ", text: typed" + (a.Count > 3 ? $", number: {Expr(a[3])}" : ""))})"); break;
            // A hidden field: stars are shown, and the change is worked out against what the field held.
            case "Secret":
                var secretIs = $"sangre_held{keys++}";
                Line($"let {secretIs}: str = {Str(a[1])}");
                Line($"{v}.field({key}, {Str(a[0])}, sangre_stars({secretIs}), ui.FieldSpec {{}}, |move typed| {Msg(a[2], $", text: sangre_secret({secretIs}, typed)")})");
                break;
            case "Tabs": Line($"ui.kit.tabs(mut {v}, {key}, {Expr(a[0])}, {Atom(Expr(a[1]))}.to_u64(), .Underline, .Dark, |picked| {Msg(a[2], ", number: picked.to_i32()")})"); break;
            case "Editor":
                // ponytail: one single-line field per line, because Blood's own multi-line editor needs a hand-written
                // window loop. Enter adds a line below (it cannot split at the caret); a selection stays in one line.
                var (ed, at, id) = ($"sangre_ed{keys}", $"sangre_at{keys}", $"sangre_id{keys++}");
                var lines = Expr(a[0]);
                string Edit(string more) => Msg(a[1], $", number: {at}.to_i32(){more}");
                string Line2(string offset) => $"{id}.child(\"r\").index({at} {offset}).child(\"f\").bits";
                Line($"{v}.col({key}, ui.Box {{ gap: 0.0 }}) {{ mut {ed} =>");
                depth++;
                Line($"let {id} = {ed}.scope_id()");
                if (a.Count > 6)
                    foreach (var (kind, colour) in new[] { ("k", "569cd6"), ("t", "4ec9b0"), ("s", "d69d85"), ("c", "57a64a"), ("n", "b5cea8"), ("p", "dcdcdc") })
                        Line($"let {id}_{kind} = {ed}.style(ui.Style {{ color: .Some({C(colour)}), font: ui.Font.sized(12.0, ui.FACE_MONO) }})");
                if (a.Count > 6) Line($"let {id}_pad = {ed}.style(ui.Style {{ pad: ui.Insets.xy(8.0, 0.0) }})");
                // Editor(lines, msg, mark, tone, top): drawing starts at line `top`, so a jump far down the file is in view.
                Line(a.Count > 4 ? $"for {at} in sangre_top({Expr(a[4])}, {lines}.len())..{lines}.len() {{" : $"for {at} in 0..{lines}.len() {{");
                depth++;
                // Editor(lines, msg, mark, tone): the marked line gets a tinted background (an error, a search hit).
                var rowStyle = "";
                if (a.Count > 2)
                {
                    Line($"let {id}_mark = {ed}.style(ui.Style {{ bg: .Some({Tone(a[3]).Replace(", 1.0)", ", 0.22)")}), radius: 3.0 }})");
                    Line($"let {id}_plain = {ed}.style(ui.Style {{}})");
                    rowStyle = $", style: if {at}.to_i32() == {Expr(a[2])} {{ {id}_mark }} else {{ {id}_plain }}";
                }
                Line($"{ed}.row_at(\"r\", {at}, ui.Box {{ gap: 8.0, align: .Center{rowStyle} }}) {{ mut r =>");
                depth++;
                Line($"r.col(\"n\", ui.Box {{ w: .Fixed {{ pt: 34.0 }}, align: .End }}) {{ mut n => n.text(\"t\", \"${{{at} + 1}}\", n.style(ui.Style {{ opacity: 0.45, font: ui.Font.sized(12.0, ui.FACE_MONO) }})) }}");
                // Editor(lines, msg, mark, tone, top, caret, Pieces): only the caret's line is a field. The others are drawn
                // as coloured pieces, which a field cannot do; Pieces(line) gives them as kind, text, kind, text...
                // (k keyword, t type, s string, c comment, n number). A click on a line moves the caret there.
                var coloured = a.Count > 6;
                if (coloured)
                {
                    if (model.GetSymbolInfo(a[6]).Symbol is not IMethodSymbol { IsStatic: true } pieces) throw new Unsupported(a[6], "anything but the name of a static method as the pieces of an Editor");
                    Line($"if {at}.to_i32() != {Atom(Expr(a[5]))} {{");
                    Line($"    let sangre_pc = {Id(pieces.Name)}({lines}[{at}]{(a.Count > 7 ? $", if {at} < {Expr(a[7])}.len() {{ {Expr(a[7])}[{at}] }} else {{ 0 }}" : "")})");
                    Line($"    r.row(\"c\", ui.Box {{ gap: 0.0, h: .Fixed {{ pt: 20.0 }}, align: .Center, style: {id}_pad }}) {{ mut c =>");
                    Line($"        for sangre_j in 0..(sangre_pc.len() / 2) {{");
                    Line($"            let sangre_k = sangre_pc[sangre_j * 2].clone()");
                    Line($"            c.row_at(\"p\", sangre_j, ui.Box {{ gap: 0.0, w: .Hug }}) {{ mut p => p.text_box(\"t\", sangre_pc[sangre_j * 2 + 1], ui.Sizing.hug(), ui.Sizing.hug(), if sangre_k == \"k\" {{ {id}_k }} else if sangre_k == \"t\" {{ {id}_t }} else if sangre_k == \"s\" {{ {id}_s }} else if sangre_k == \"c\" {{ {id}_c }} else if sangre_k == \"n\" {{ {id}_n }} else {{ {id}_p }}) }}");
                    Line("        }");
                    Line("    }");
                    Line($"    r.on_click({Edit($", change: 3, focus: {Line2("")}")})");
                    Line("} else {");
                    depth++;
                    if (Root(a[0]).Var is IParameterSymbol holder && SymbolEqualityComparer.Default.Equals(holder.Type, appRun!.TypeArguments[0]))
                    {
                        var held = IsShared(holder.Type) ? $"sangre_heap.{TypeName(holder.Type)}[{Id(holder.Name)}]" : Id(holder.Name);
                        Line($"if {held}.sangre_seen.load(.SeqCst) != {at} + 1 {{ {held}.sangre_seen.store({at} + 1, .SeqCst); {held}.sangre_want.store({Line2("")}, .SeqCst) }}");
                    }
                }
                string Move(string by) => coloured ? Msg(a[1], $", number: {at}.to_i32() {by}, change: 3, focus: {Line2(by)}") : Edit($", change: 3, focus: {Line2(by)}");
                Line($"r.field(\"f\", \" \", {lines}[{at}], ui.FieldSpec {{ h: .Fixed {{ pt: 20.0 }}, font: .Some(ui.Font.sized(12.0, ui.FACE_MONO)) }}, |move typed| {Edit(", text: typed")})");
                Line($"r.on_key(.Enter, ui.Mods {{}}, {Edit($", change: 1, focus: {Line2("+ 1")}")})");
                Line($"if {at} > 0 {{ r.on_key(.Up, ui.Mods {{}}, {Move("- 1")}) }}");
                Line($"if {at} + 1 < {lines}.len() {{ r.on_key(.Down, ui.Mods {{}}, {Move("+ 1")}) }}");
                Line($"if {at} > 0 && {lines}[{at}].len() == 0 {{ r.on_key(.Backspace, ui.Mods {{}}, {Edit($", change: 2, focus: {Line2("- 1")}")}) }}");
                if (coloured) { depth--; Line("}"); }
                depth--;
                Line("}");
                depth--;
                Line("}");
                depth--;
                Line("}");
                break;
            case "Cells":
                // One row of a table: fixed-width cells, the last one takes the rest. The arrays are written out in place.
                if (a[0] is not (ImplicitArrayCreationExpressionSyntax or ArrayCreationExpressionSyntax or CollectionExpressionSyntax) || a[1] is not (ImplicitArrayCreationExpressionSyntax or ArrayCreationExpressionSyntax or CollectionExpressionSyntax))
                {
                    // Arrays the program worked out, as a table drawn from data has them: one loop over the cells.
                    var (cmpSt, cmpV, cmpHead) = ($"sangre_st{keys}", $"sangre_r{keys++}", a.Count is 3 or 5);
                    Line($"let {cmpSt} = {v}.style(ui.Style {{ pad: ui.Insets.xy(12.0, 4.0){(cmpHead ? ", bg: .Some(ui.Color.from_rgb(0x202024u32, 1.0)), color: .Some(ui.Color.from_rgb(0x8d8d98u32, 1.0))" : a.Count > 3 ? ", hover_bg: .Some(ui.Color.from_rgb(0x26262cu32, 1.0))" : "")} }})");
                    Line($"{v}.row({key}, ui.Box {{ gap: 8.0, style: {cmpSt} }}) {{ mut {cmpV} =>");
                    Line($"    let sangre_ct = {Expr(a[0])}");
                    Line($"    let sangre_cw = {Expr(a[1])}");
                    Line($"    for sangre_c in 0..sangre_ct.len() {{");
                    Line($"        if sangre_c + 1 < sangre_ct.len() && sangre_c < sangre_cw.len() {{");
                    Line($"            {cmpV}.col_at(\"c\", sangre_c, ui.Box {{ w: .Fixed {{ pt: sangre_cw[sangre_c].to_f32() }} }}) {{ mut n => n.text(\"t\", sangre_ct[sangre_c], n.style(ui.Style.plain().with_font(ui.Font.sized(12.0, ui.FACE_{(cmpHead ? "SEMIBOLD" : "REGULAR")})))) }}");
                    Line($"        }} else {{");
                    Line($"            {cmpV}.col_at(\"c\", sangre_c, ui.Box {{}}) {{ mut n => n.text(\"t\", sangre_ct[sangre_c], n.style(ui.Style.plain().with_font(ui.Font.sized(12.0, ui.FACE_{(cmpHead ? "SEMIBOLD" : "REGULAR")})))) }}");
                    Line($"        }}");
                    Line($"    }}");
                    Line("}");
                    if (a.Count > 3) Line($"{v}.on_click({Msg(a[^2], $", number: {Expr(a[^1])}")})");
                    break;
                }
                List<ExpressionSyntax> Items(ExpressionSyntax arr) => arr switch
                {
                    ImplicitArrayCreationExpressionSyntax im => im.Initializer.Expressions.ToList(),
                    ArrayCreationExpressionSyntax ar => ar.Initializer!.Expressions.ToList(),
                    _ => ((CollectionExpressionSyntax)arr).Elements.Select(x => ((ExpressionElementSyntax)x).Expression).ToList(),
                };
                var (texts, widths) = (Items(a[0]), Items(a[1]));
                var (cellSt, cellV) = ($"sangre_st{keys}", $"sangre_r{keys++}");
                var head = a.Count is 3 or 5; // Cells(texts, widths, true) is a header row; with a message after it, one you can click
                Line($"let {cellSt} = {v}.style(ui.Style {{ pad: ui.Insets.xy(12.0, 4.0){(head ? ", bg: .Some(ui.Color.from_rgb(0x202024u32, 1.0)), color: .Some(ui.Color.from_rgb(0x8d8d98u32, 1.0))" : a.Count > 3 ? ", hover_bg: .Some(ui.Color.from_rgb(0x26262cu32, 1.0))" : "")} }})");
                Line($"{v}.row({key}, ui.Box {{ gap: 8.0, style: {cellSt} }}) {{ mut {cellV} =>");
                for (var c = 0; c < texts.Count; c++)
                    Line(c < widths.Count && c < texts.Count - 1
                        ? $"    {cellV}.col(\"c{c}\", ui.Box {{ w: .Fixed {{ pt: {Pt(widths[c])} }} }}) {{ mut n => n.text(\"t\", {Str(texts[c])}, n.style(ui.Style.plain().with_font(ui.Font.sized(12.0, ui.FACE_{(head ? "SEMIBOLD" : "REGULAR")})))) }}"
                        : $"    {cellV}.text(\"c{c}\", {Str(texts[c])}, {cellV}.style(ui.Style.plain().with_font(ui.Font.sized(12.0, ui.FACE_{(head ? "SEMIBOLD" : "REGULAR")}))))");
                Line("}");
                if (a.Count > 3) Line($"{v}.on_click({Msg(a[^2], $", number: {Expr(a[^1])}")})");
                break;
            case "Code": Text("ui.Style.plain().with_font(ui.Font.sized(12.0, ui.FACE_MONO))"); break;
            case "Scroll" when a.Count == 2: Group(1, $"{v}.scroll({key}, ui.Box {{ h: .Fixed {{ pt: {Pt(a[0])} }}, gap: 4.0 }})"); break;
            case "Scroll": Group(0, $"{v}.scroll({key}, ui.Box {{ h: .Fill, gap: 4.0 }})"); break;
            case "Split": Group(a.Count - 1, $"{v}.row({key}, ui.Box {{ h: .Fill, gap: {(a.Count > 1 ? "0.0" : "12.0")} }})"); break;
            case "Fill": Group(0, $"{v}.col({key}, ui.Box {{ h: .Fill, gap: 8.0 }})"); break;
            case "Panel":
                var st = $"sangre_st{keys++}";
                Line($"let {st} = {v}.style(ui.Style {{ bg: .Some(ui.Color.from_rgb(0x1e1e22u32, 1.0)), radius: 8.0, pad: ui.Insets.all(10.0) }})");
                Group(1, $"{v}.col({key}, ui.Box {{ w: .Fixed {{ pt: {Pt(a[0])} }}, h: .Fill, gap: 4.0, style: {st} }})");
                break;
            case "Card":
                if (a[2] is not SimpleLambdaExpressionSyntax card) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Card");
                Line($"ui.kit.card_titled(mut {v}, {key}, {Str(a[0])}, {Str(a[1])}, .Elevated, .Dark) {{ mut {Id(card.Parameter.Identifier.Text)} =>");
                Inside(card, name);
                Line("}");
                break;
            case "Checkbox": Line($"ui.kit.checkbox(mut {v}, {key}, {Str(a[0])}, if {Expr(a[1])} {{ .Checked }} else {{ .Unchecked }}, {Msg(a[2], a.Count > 3 ? $", number: {Expr(a[3])}" : "")}, .Dark)"); break;
            case "Radio": Line($"ui.kit.radio_group(mut {v}, {key}, {Expr(a[0])}, {Atom(Expr(a[1]))}.to_u64(), .Dark, |picked| {Msg(a[2], ", number: picked.to_i32()")})"); break;
            case "Segments": Line($"ui.kit.segments(mut {v}, {key}, {Expr(a[0])}, {Atom(Expr(a[1]))}.to_u64(), {Pt(a[2])}, .Dark, |picked| {Msg(a[3], ", number: picked.to_i32()")})"); break;
            // Select(placeholder, options, selected, open, toggle, pick): the list drops while `open`; -1 is nothing chosen.
            case "Select": Line($"ui.kit.select(mut {v}, {key}, {Str(a[0])}, {Expr(a[1])}, if {Atom(Expr(a[2]))} < 0 {{ .None }} else {{ .Some({Atom(Expr(a[2]))}.to_u64()) }}, {Expr(a[3])}, .Dark, {Msg(a[4], a.Count > 6 ? $", number: {Expr(a[6])}" : "")}, |picked| {Msg(a[5], ", number: picked.to_i32()" + (a.Count > 6 ? $", change: {Expr(a[6])}" : ""))})"); break;
            // ponytail: whole numbers only, because a message carries an int. A fraction needs a double in the message.
            case "Slider": Line($"ui.kit.slider(mut {v}, {key}, {Str(a[0])}, {Atom(Expr(a[1]))}.to_f32(), ui.kit.SliderSpec {{ min: {Pt(a[2])}, max: {Pt(a[3])}, step: 1.0 }}, .Dark, |slid| {Msg(a[4], ", number: slid.round().to_i32()")})"); break;
            case "Callout": Line($"ui.kit.callout(mut {v}, {key}, .{(Member(a[0]) is "Neutral" or "Accent" ? "Info" : Member(a[0]))}, {Str(a[1])}, {Str(a[2])}, .Dark)"); break;
            case "Spinner": Line($"ui.kit.spinner(mut {v}, {key}, 18.0, ui.Color.from_rgb(0xe5484du32, 1.0))"); break;
            case "Area": Line($"{v}.field({key}, {Str(a[0])}, {Str(a[1])}, ui.FieldSpec {{ h: .Fixed {{ pt: {Pt(a[2])} }} }}, |move typed| {Msg(a[3], ", text: typed")})"); break;
            case "Dialog":
                if (a[3] is not SimpleLambdaExpressionSyntax dialog) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Dialog");
                Line($"ui.kit.dialog(mut {v}, {key}, {Expr(a[0])}, {Str(a[1])}, .Dark, {Msg(a[2])}) {{ mut {Id(dialog.Parameter.Identifier.Text)} =>");
                Inside(dialog, name);
                Line("}");
                break;
            case "Switch": Line($"ui.kit.switch(mut {v}, {key}, {Str(a[0])}, {Expr(a[1])}, {Msg(a[2])}, .Dark)"); break;
            case "Row" or "Column":
                if (a[0] is not SimpleLambdaExpressionSyntax lambda) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Row or Column");
                Line($"{v}.{(name == "Row" ? "row" : "col")}({key}, ui.Box {{ gap: 8.0{(name == "Row" ? ", align: .Center" : "")} }}) {{ mut {Id(lambda.Parameter.Identifier.Text)} =>");
                Inside(lambda, name);
                Line("}");
                break;
            default: throw new Unsupported(inv, $"View.{name}");
        }
    }

    void Section(SwitchStatementSyntax sw, SwitchSectionSyntax sec)
    {
        var statements = sec.Statements.Count == 1 && sec.Statements[0] is BlockSyntax block ? block.Statements : sec.Statements;
        var last = statements.LastOrDefault() as BreakStatementSyntax;
        // Any other `break` would leave the switch early; as an if/else chain it would leave the enclosing loop instead.
        foreach (var br in sec.DescendantNodes().OfType<BreakStatementSyntax>())
            if (br != last && br.Ancestors().First(x => x is SwitchStatementSyntax or WhileStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or DoStatementSyntax) == sw)
                throw new Unsupported(br, "a break in the middle of a switch case");
        depth++;
        foreach (var x in statements) if (x != last) Stmt(x);
        depth--;
    }

    void Body(StatementSyntax s) // statement as the body of if/while: always braces in Blood
    {
        depth++;
        if (s is BlockSyntax b) foreach (var x in b.Statements) Stmt(x); else Stmt(s);
        depth--;
    }

    void Stmt(StatementSyntax s)
    {
        if (s is not BlockSyntax) marking = s;
        // `map.TryGetValue(key, out var found)`: found exists from this statement on
        if (s is not IfStatementSyntax { Parent: ElseClauseSyntax })
            foreach (var made in s.DescendantNodes(n => n == s || n is not StatementSyntax and not AnonymousFunctionExpressionSyntax || n is IfStatementSyntax { Parent: ElseClauseSyntax }).OfType<DeclarationExpressionSyntax>())
                if (made is { Designation: SingleVariableDesignationSyntax name, Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "TryGetValue" } } } } && model.GetDeclaredSymbol(name) is ILocalSymbol found)
                    Line($"let {Id(name.Identifier.Text)}: {Ty(Bare(found.Type), made)} = {Zero(Bare(found.Type), made)}");
                else if (made.Parent is not ArgumentSyntax { RefKindKeyword.Text: "out" }) { } // var (a, b) = ...: taken apart where the statement is written
                else throw new Unsupported(made, "`out var` anywhere but Dictionary.TryGetValue");
        switch (s) // the queries this statement is sure to run, as loops in front of it
        {
            case ExpressionStatementSyntax x: Queries(x.Expression); break;
            case LocalDeclarationStatementSyntax d0: foreach (var v in d0.Declaration.Variables) Queries(v.Initializer?.Value); break;
            case ReturnStatementSyntax r0: Queries(r0.Expression); break;
            case ThrowStatementSyntax t0: Queries(t0.Expression); break;
            case IfStatementSyntax { Parent: not ElseClauseSyntax } i0: Queries(i0.Condition); break;
            case ForEachStatementSyntax f0: Queries(f0.Expression); break;
        }
        switch (s)
        {
            case BlockSyntax b:
                Line("{"); Body(b); Line("}");
                break;
            case LocalDeclarationStatementSyntax d:
                foreach (var v in d.Declaration.Variables) { Local(v); CellStart(v); }
                break;
            case ExpressionStatementSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax ma } inv } when IsView(model.GetTypeInfo(ma.Expression).Type):
                ViewCall(ma, inv);
                break;
            case ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { Left: TupleExpressionSyntax or DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax } } apart }:
                Line($"let sangre_t{hoists}: {Ty(model.GetTypeInfo(apart.Right).ConvertedType ?? model.GetTypeInfo(apart.Right).Type, apart)} = {Owned(apart.Right)}");
                Deconstruct(apart.Left, $"sangre_t{hoists++}", model.GetTypeInfo(apart.Right).ConvertedType ?? model.GetTypeInfo(apart.Right).Type!);
                break;
            case ForEachVariableStatementSyntax fv:
            {
                if (model.GetTypeInfo(fv.Expression).Type is var over2 && !IsSeq(over2)) throw new Unsupported(fv, "foreach with (a, b) over anything but an array or a List");
                var each = $"sangre_t{hoists++}";
                var key = LoopKey();
                Line($"for {each} in {Expr(fv.Expression)} {{");
                depth++; Deconstruct(fv.Variable, each, SeqElem(over2!)); depth--;
                Tick(key); loops.Push(null); Body(fv.Statement); loops.Pop(); Untick(key);
                Line("}");
                break;
            }
            case ExpressionStatementSyntax e:
                var back = TakeOut(e.Expression);
                Line(Effect(e.Expression));
                foreach (var line in back) Line(line);
                break;
            case SwitchStatementSyntax sw: // becomes an if/else chain
                if (Unparen(sw.Expression) is not (IdentifierNameSyntax or MemberAccessExpressionSyntax)) throw new Unsupported(sw, "switch on anything but a variable or a field");
                var subject = Expr(sw.Expression);
                var open = false;
                foreach (var sec in sw.Sections.Where(x => !x.Labels.Any(l => l is DefaultSwitchLabelSyntax)))
                {
                    var tests = sec.Labels.Select(l => l is CaseSwitchLabelSyntax c ? $"{subject} == {Atom(Expr(c.Value))}"
                        : l is CasePatternSwitchLabelSyntax cp ? Pattern(sw.Expression, cp.Pattern) + (cp.WhenClause != null ? $" && {Atom(Expr(cp.WhenClause.Condition))}" : "")
                        : throw new Unsupported(l, "this case"));
                    Line($"{(open ? "} else " : "")}if {string.Join(" || ", tests)} {{");
                    open = true;
                    Section(sw, sec);
                }
                if (sw.Sections.FirstOrDefault(x => x.Labels.Any(l => l is DefaultSwitchLabelSyntax)) is { } fallback)
                {
                    if (fallback.Labels.Count > 1) throw new Unsupported(fallback, "default sharing a section with a case");
                    Line(open ? "} else {" : "{");
                    open = true;
                    Section(sw, fallback);
                }
                if (open) Line("}");
                break;
            case IfStatementSyntax i:
                Line($"if {Expr(i.Condition)} {{");
                Body(i.Statement);
                for (var el = i.Else; el != null;)
                {
                    if (el.Statement is IfStatementSyntax ei) { Line($"}} else if {Expr(ei.Condition)} {{"); Body(ei.Statement); el = ei.Else; }
                    else { Line("} else {"); Body(el.Statement); el = null; }
                }
                Line("}");
                break;
            case WhileStatementSyntax w:
                var wk = LoopKey();
                Line($"while {Expr(w.Condition)} {{");
                Tick(wk); loops.Push(null); Body(w.Statement); Collect(w, w.Statement); loops.Pop(); Untick(wk);
                Line("}");
                break;
            case ForEachStatementSyntax fe:
                var queried = hoisted.ContainsKey(Unparen(fe.Expression));
                if (model.GetTypeInfo(fe.Expression).Type is var over && !queried && !IsSeq(over) && !IsDict(over) && !IsDictPart(over)) throw new Unsupported(fe, "foreach over anything but an array, a List or a Dictionary");
                var fk = LoopKey();
                var item = model.GetDeclaredSymbol(fe);
                var edits = !IsShared((item as ILocalSymbol)?.Type) && fe.Statement.DescendantNodesAndSelf().SelectMany(Touched).Any(r => Same2(r.Var, item));
                if (edits && queried && IsObj(((ILocalSymbol)item!).Type)) throw new Unsupported(fe, "changing the objects a query gives (loop over the list itself and test inside)");
                var overText = Expr(fe.Expression);
                if (Unparen(fe.Expression) is ImplicitArrayCreationExpressionSyntax or ArrayCreationExpressionSyntax)
                {
                    // an array written in place needs a name: Blood cannot tell the type of its numbers otherwise
                    Line($"let sangre_a{hoists}: {Ty(over, fe)} = {overText}");
                    overText = $"sangre_a{hoists++}";
                }
                // What a loop walks must stay while objects are freed inside it. A variable or a field does; the
                // result of a call gets a name here and is followed from there.
                var stays = Unparen(fe.Expression).DescendantNodesAndSelf().All(n => n is IdentifierNameSyntax or MemberAccessExpressionSyntax or ElementAccessExpressionSyntax or ThisExpressionSyntax or BracketedArgumentListSyntax or ArgumentSyntax or LiteralExpressionSyntax)
                    && !queried && !overText.StartsWith("sangre_a")
                    && Unparen(fe.Expression).DescendantNodesAndSelf().Where(n => n is IdentifierNameSyntax).All(n => model.GetSymbolInfo(n).Symbol is ILocalSymbol or IParameterSymbol or IFieldSymbol or IPropertySymbol { IsIndexer: false } && (model.GetSymbolInfo(n).Symbol is not IPropertySymbol prop || IsData(prop)));
                var walks = stays || !CanSweep;
                var named = false;
                if (!walks && !IsDict(over) && (over is IArrayTypeSymbol oa ? oa.ElementType : (over as INamedTypeSymbol)?.TypeArguments.FirstOrDefault()) is { } elem && Reach("x", elem, false, "sangre_heap", "", new HashSet<ISymbol>(SymbolEqualityComparer.Default), fe) is { } needs)
                {
                    if (needs != "")
                    {
                        Line($"let sangre_f{hoists}: Vec<{TyDecl(elem, fe)}> = {overText}");
                        overText = $"sangre_f{hoists++}";
                        walked.Add((overText, elem));
                        named = true;
                    }
                    walks = true;
                }
                if (!walks) walked.Add(null);
                Line($"for {Id(fe.Identifier.Text)} in {(edits ? "mut " : "")}{overText}{(IsSet(over) ? ".keys()" : IsDict(over) ? ".entries()" : "")} {{");
                Tick(fk); loops.Push(null); Body(fe.Statement); Collect(fe, fe.Statement); loops.Pop(); Untick(fk);
                if (!walks || named) walked.RemoveAt(walked.Count - 1);
                Line("}");
                break;
            case ForStatementSyntax f:
                Line("{"); depth++; // own scope for the loop variable
                if (f.Declaration != null) foreach (var v in f.Declaration.Variables) { Local(v); CellStart(v); }
                foreach (var init in f.Initializers) Line(Effect(init));
                var lk = LoopKey();
                Line($"while {(f.Condition != null ? Expr(f.Condition) : "true")} {{");
                Tick(lk); loops.Push(f); Body(f.Statement); Collect(f, f.Statement); loops.Pop(); Untick(lk);
                depth++; foreach (var inc in f.Incrementors) Line(Effect(inc)); depth--;
                Line("}");
                depth--; Line("}");
                break;
            case ThrowStatementSyntax th:
                Line(Throw(th.Expression, th));
                break;
            case TryStatementSyntax tr:
                Try(tr);
                break;
            case ReturnStatementSyntax r:
                Line(r.Expression != null ? $"return {Stored(r.Expression, returnsOpt)}" : "return");
                break;
            case BreakStatementSyntax:
                Line("break");
                break;
            case ContinueStatementSyntax:
                // `continue` in a C# for loop still runs the incrementors
                if (loops.Peek() is { } loop) foreach (var inc in loop.Incrementors) Line(Effect(inc));
                Line("continue");
                break;
            default:
                throw new Unsupported(s, $"'{s.Kind()}'");
        }
    }

    // Widgets made in a loop need different keys each time round: a counter per loop, only in methods that draw.
    string? LoopKey()
    {
        if (!drawing) return null;
        var name = $"sangre_i{loopIds++}";
        Line($"let {name}: u64 = 0");
        return name;
    }
    void Tick(string? k) { if (k == null) return; depth++; Line($"{k} += 1"); depth--; loopKeys.Add(k); }
    void Untick(string? k) { if (k != null) loopKeys.Remove(k); }

    // A second name for an object that lives somewhere else: `var doc = s.Docs[i];`. C# makes a reference; Blood has
    // one owner per object, so the name stands for the place itself, with every index taken once, at this line.
    // That is the same thing as long as the lists on the way are not restructured while the name is in use.
    readonly Dictionary<ISymbol, string> aliases = new(SymbolEqualityComparer.Default);
    readonly Dictionary<ISymbol, List<string>> aliasShapes = new(SymbolEqualityComparer.Default);
    int aliasIds;

    bool IsAliasInit(ITypeSymbol? type, ExpressionSyntax init)
    {
        var u = Unparen(init);
        if (!(IsObj(type) || IsSeq(type) || IsDict(type)) || model.GetConstantValue(u).HasValue) return false;
        return u switch
        {
            ElementAccessExpressionSyntax el => IsSeq(model.GetTypeInfo(el.Expression).Type),
            MemberAccessExpressionSyntax m => IsData(model.GetSymbolInfo(m).Symbol),
            IdentifierNameSyntax id => IsObj(type) && model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol,
            _ => false,
        };
    }

    // The root variable and the steps from it: ".Docs", "[]", ".Lines". Null when the expression is not a plain path.
    List<string>? Shape(ExpressionSyntax e)
    {
        switch (Unparen(e))
        {
            case IdentifierNameSyntax id when model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol:
                var sym = model.GetSymbolInfo(id).Symbol!;
                return aliasShapes.TryGetValue(sym, out var known) ? [.. known] : [$"{sym.Name}@{sym.Locations[0].SourceSpan.Start}"];
            case IdentifierNameSyntax id when IsData(model.GetSymbolInfo(id).Symbol): return ["this", "." + id.Identifier.Text];
            case ThisExpressionSyntax: return ["this"];
            case MemberAccessExpressionSyntax m when IsData(model.GetSymbolInfo(m).Symbol):
                var before = Shape(m.Expression);
                before?.Add("." + m.Name.Identifier.Text);
                return before;
            case ElementAccessExpressionSyntax el:
                var list = Shape(el.Expression);
                list?.Add("[]");
                return list;
            default: return null;
        }
    }

    string AliasPath(ExpressionSyntax e)
    {
        switch (Unparen(e))
        {
            case ElementAccessExpressionSyntax { ArgumentList.Arguments: [var at] } el when IsSeq(model.GetTypeInfo(el.Expression).Type):
                var before = AliasPath(el.Expression);
                var ix = $"sangre_ix{aliasIds++}";
                Line($"let {ix}: u64 = {Index(at.Expression)}");
                return $"{before}[{ix}]";
            case MemberAccessExpressionSyntax m when IsData(model.GetSymbolInfo(m).Symbol) && Shape(m) != null:
                return $"{AliasPath(m.Expression)}.{Id(Field(model.GetSymbolInfo(m).Symbol!))}";
            case var plain when Shape(plain) != null: return Core(plain);
            default: throw Share(e, model.GetTypeInfo(e).Type, $"a second reference to '{e}' (only a plain path such as a.b[i].c can get a second name)");
        }
    }

    static readonly HashSet<string> Restructuring = ["Add", "Insert", "RemoveAt", "Remove", "Clear", "Sort", "Reverse"];
    HashSet<ISymbol>? restructures; // methods that add to, remove from or reorder some list, themselves or through a call

    bool Restructures(IMethodSymbol callee)
    {
        if (restructures == null)
        {
            restructures = new(SymbolEqualityComparer.Default);
            var methods = model.Nodes.OfType<BaseMethodDeclarationSyntax>().ToList();
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var m in methods)
                    if (m.DescendantNodes().Any(n => n is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax call } inv
                            && (Restructuring.Contains(call.Name.Identifier.Text) && (IsList(model.GetTypeInfo(call.Expression).Type) || IsDict(model.GetTypeInfo(call.Expression).Type))
                                || model.GetSymbolInfo(inv).Symbol is IMethodSymbol other && restructures.Contains(other))
                            || n is InvocationExpressionSyntax plain && model.GetSymbolInfo(plain).Symbol is IMethodSymbol o2 && restructures.Contains(o2)
                            || n is AssignmentExpressionSyntax { Left: var left } && Unparen(left) is not IdentifierNameSyntax && model.GetTypeInfo(left).Type is var lt && (IsObj(lt) || IsSeq(lt) || IsDict(lt))))
                        changed |= restructures.Add(model.GetDeclaredSymbol(m)!);
            }
        }
        return restructures.Contains(callee);
    }

    // Refuses the cases where the place could stop being the object the C# name still means.
    void CheckAlias(VariableDeclaratorSyntax v, List<string> shape)
    {
        bool Prefix(List<string>? p, bool proper) => p != null && p.Count <= shape.Count - (proper ? 1 : 0) && p.SequenceEqual(shape.Take(p.Count));
        var block = v.FirstAncestorOrSelf<BlockSyntax>() ?? (SyntaxNode)v.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>()!;
        foreach (var node in block.DescendantNodes().Where(n => n.SpanStart > v.Span.End))
        {
            string? why = null;
            if (node is AssignmentExpressionSyntax { OperatorToken.Text: "=" } set && Prefix(Shape(set.Left), false)) why = $"'{set.Left}' is given a new value";
            else if (node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax call } inv)
            {
                var recv = Shape(call.Expression);
                if (Restructuring.Contains(call.Name.Identifier.Text) && Prefix(recv, true) && shape[recv!.Count] == "[]") why = $"'{call.Expression}' is changed by {call.Name}";
            }
            if (why == null && node is InvocationExpressionSyntax any && model.GetSymbolInfo(any).Symbol is IMethodSymbol callee && Mine(callee) && Restructures(callee)
                && (any.ArgumentList.Arguments.Any(x => Shape(x.Expression) is { } arg && arg[0] == shape[0] && Prefix(arg, false))
                    || shape[0] == "this" && !callee.IsStatic))
                why = $"{callee.Name} may add to or remove from the lists it lives in";
            if (why != null)
                throw Share(v, ((ILocalSymbol)model.GetDeclaredSymbol(v)!).Type, $"'{v.Identifier.Text}' as a second name for '{v.Initializer!.Value}' here: later {why} (line {node.GetLocation().GetLineSpan().StartLinePosition.Line + 1}), and Sangre could not keep the name on the same object");
        }
    }

    void Local(VariableDeclaratorSyntax v)
    {
        if (v.Initializer == null) throw new Unsupported(v, "locals without an initial value");
        var type = ((ILocalSymbol)model.GetDeclaredSymbol(v)!).Type;
        if (type.TypeKind == TypeKind.Delegate && model.GetDeclaredSymbol(v) is ILocalSymbol inlined && Inlined(inlined))
        {
            // `Func<int, int> twice = x => x * 2;` writes nothing: each `twice(n)` becomes the expression itself.
            if (v.Initializer.Value is not LambdaExpressionSyntax { ExpressionBody: not null } fn) throw new Unsupported(v, "a delegate variable that is not `x => expression`");
            var me = model.GetDeclaredSymbol(v)!;
            var again = v.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>()!.DescendantNodes().OfType<AssignmentExpressionSyntax>().FirstOrDefault(a => Same2(model.GetSymbolInfo(a.Left).Symbol, me));
            if (again != null) throw new Unsupported(again, "giving a delegate variable a second lambda");
            lambdas[me] = fn;
            return;
        }
        var written = ((VariableDeclarationSyntax)v.Parent!).Type;
        if (written.IsVar && IsNull(v.Initializer.Value)) throw new Unsupported(v, "`var` with null (write the type: `string? name = null`)");
        // `var cur = head;` then `cur = cur.Next;`: a walk along shared objects ends in null, so the variable can hold it
        var walks = written.IsVar && IsShared(type) && model.GetDeclaredSymbol(v) is { } walker && v.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>()!.DescendantNodes().OfType<AssignmentExpressionSyntax>()
            .Any(a => Same2(model.GetSymbolInfo(a.Left).Symbol, walker) && (IsNull(a.Right) || IsOpt(a.Right)));
        if (written is NullableTypeSyntax || written.IsVar && IsOpt(v.Initializer.Value) || walks)
        {
            optLocals.Add(model.GetDeclaredSymbol(v)!);
            Line($"let {Id(v.Identifier.Text)}: Option<{Ty(Bare(type), v)}> = {Stored(v.Initializer.Value, true)}");
            return;
        }
        if (!IsShared(type) && IsAliasInit(type, v.Initializer.Value) && Shape(v.Initializer.Value) is { } shape)
        {
            CheckAlias(v, shape);
            var local = model.GetDeclaredSymbol(v)!;
            var place = AliasPath(v.Initializer.Value);
            aliases[local] = place;
            aliasShapes[local] = shape;
            return;
        }
        Line($"let {Id(v.Identifier.Text)}: {Ty(type, v)} = {Owned(v.Initializer.Value)}");
    }

    // ---- null. A variable, field, parameter or result declared with `?` is a Blood Option; `null` is `.None`.
    // Reading it where a plain value is wanted takes the value out; on null the program stops, where C# throws
    // NullReferenceException.
    readonly HashSet<ISymbol> optLocals = new(SymbolEqualityComparer.Default);
    readonly Dictionary<SyntaxNode, string> hoisted = [];
    bool returnsOpt;

    static bool IsNullableType(ITypeSymbol? t) => t is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } or { IsReferenceType: true, NullableAnnotation: NullableAnnotation.Annotated };
    static ITypeSymbol Bare(ITypeSymbol t) => t is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } n ? n.TypeArguments[0] : t.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
    static bool IsNull(ExpressionSyntax e) => Unparen(e).IsKind(SyntaxKind.NullLiteralExpression);
    bool IsOptSym(ISymbol? s) => s switch
    {
        ILocalSymbol l => optLocals.Contains(l),
        IParameterSymbol p => Mine(p.ContainingSymbol) && IsNullableType(p.Type),
        IFieldSymbol f => Mine(f) && IsNullableType(f.Type),
        IPropertySymbol p => Mine(p) && IsNullableType(p.Type),
        IMethodSymbol m => Mine(m) && IsNullableType(m.ReturnType),
        _ => false,
    };

    // Is this expression an Option on the Blood side?
    bool IsOpt(ExpressionSyntax e)
    {
        var u = Unparen(e);
        if (hoisted.ContainsKey(u)) return hoistedOpt.Contains(u);
        return u switch
        {
            LiteralExpressionSyntax => IsNull(u),
            IdentifierNameSyntax or MemberAccessExpressionSyntax or InvocationExpressionSyntax => IsOptSym(model.GetSymbolInfo(u).Symbol),
            ConditionalAccessExpressionSyntax => true,
            ConditionalExpressionSyntax c => IsOpt(c.WhenTrue) || IsOpt(c.WhenFalse),
            BinaryExpressionSyntax { OperatorToken.Text: "??" } b => IsOpt(b.Right),
            CastExpressionSyntax c => IsNullableType(model.GetTypeInfo(c.Type).Type),
            _ => false,
        };
    }

    // The expression as a Blood Option.
    string OptOf(ExpressionSyntax e)
    {
        var u = Unparen(e);
        if (hoistedOpt.Contains(u)) return hoisted[u];
        switch (u)
        {
            case LiteralExpressionSyntax when IsNull(u): return ".None";
            case ConditionalAccessExpressionSyntax { WhenNotNull: MemberBindingExpressionSyntax bound } ca:
                var member = model.GetSymbolInfo(bound).Symbol;
                var read = member is IPropertySymbol { Name: "Length", ContainingType.SpecialType: SpecialType.System_String } ? "sangre_v.len().to_i32()"
                    : IsData(member) ? $"sangre_v.{Id(Field(member!))}.clone()"
                    : throw new Unsupported(u, "`?.` followed by anything but a field or Length");
                var from = IsOpt(ca.Expression) ? OptOf(ca.Expression) : $".Some({Expr(ca.Expression)})";
                return $"(match {from} {{ .Some(sangre_v) => {(IsOptSym(member) ? read : $"Option.Some({read})")}, .None => Option<{Ty(Bare(model.GetTypeInfo(bound).Type!), u)}>.None }})";
            case ConditionalAccessExpressionSyntax: throw new Unsupported(u, "`?.` followed by anything but a field or Length");
            case ConditionalExpressionSyntax c: return $"(if {Expr(c.Condition)} {{ {Stored(c.WhenTrue, true)} }} else {{ {Stored(c.WhenFalse, true)} }})";
            case BinaryExpressionSyntax { OperatorToken.Text: "??" } b: return $"(if {Atom(OptOf(b.Left))}.is_some() {{ {Stored(b.Left, true)} }} else {{ {Stored(b.Right, true)} }})";
            case CastExpressionSyntax c: return Stored(c.Expression, true);
            default: return Core(u);
        }
    }

    string Unwrap(string option, ITypeSymbol type, SyntaxNode at) =>
        $"(match {option} {{ .Some(sangre_v) => sangre_v, .None => {{ assert false; {Zero(Bare(type), at)}{(Bare(type).SpecialType is >= SpecialType.System_SByte and <= SpecialType.System_Double ? Ty(Bare(type), at) : "")} }} }})";

    readonly Dictionary<ISymbol, LambdaExpressionSyntax> lambdas = new(SymbolEqualityComparer.Default);

    // `twice(n + 1)`: the lambda's expression with the arguments in the place of its parameters.
    string Inline(InvocationExpressionSyntax call, LambdaExpressionSyntax fn)
    {
        var pars = fn is SimpleLambdaExpressionSyntax one ? [one.Parameter] : ((ParenthesizedLambdaExpressionSyntax)fn).ParameterList.Parameters.ToList();
        for (var i = 0; i < pars.Count; i++)
        {
            var arg = call.ArgumentList.Arguments[i].Expression;
            var sym = model.GetDeclaredSymbol(pars[i])!;
            var uses = fn.ExpressionBody!.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Count(x => Same2(model.GetSymbolInfo(x).Symbol, sym));
            if (uses > 1 && arg.DescendantNodesAndSelf().Any(x => x is InvocationExpressionSyntax or AssignmentExpressionSyntax or PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax { OperatorToken.Text: "++" or "--" }))
                throw new Unsupported(arg, "this argument to a lambda that uses it more than once (put it in a variable first)");
            var text = Atom(Expr(arg));
            // a bare number has no type once it stands alone in the expression: 21 becomes 21i32
            aliases[sym] = text.All(ch => char.IsDigit(ch) || ch == '.') ? text + Ty(((IParameterSymbol)sym).Type, arg) : text;
        }
        var result = ((IMethodSymbol)model.GetSymbolInfo(fn).Symbol!).ReturnsVoid ? Effect(fn.ExpressionBody!) : $"({Expr(fn.ExpressionBody!)})";
        return result;
    }

    // A pattern as a test: `> 5`, `1 or 2`, `not null`, `Circle c`.
    string Pattern(ExpressionSyntax subject, PatternSyntax p)
    {
        switch (p)
        {
            case DiscardPatternSyntax: return "true";
            case ParenthesizedPatternSyntax q: return Pattern(subject, q.Pattern);
            case ConstantPatternSyntax c when IsNull(c.Expression): return $"{Atom(OptOf(subject))}.is_none()";
            case ConstantPatternSyntax c when model.GetSymbolInfo(c.Expression).Symbol is INamedTypeSymbol named && family.ContainsKey(named): return TagTest(Obj(subject), named);
            case ConstantPatternSyntax c: return $"({Atom(Expr(subject))} == {Atom(Expr(c.Expression))})";
            case RelationalPatternSyntax r: return $"({Atom(Expr(subject))} {r.OperatorToken.Text} {Atom(Expr(r.Expression))})";
            case BinaryPatternSyntax b: return $"({Pattern(subject, b.Left)} {(b.OperatorToken.Text == "or" ? "||" : "&&")} {Pattern(subject, b.Right)})";
            case UnaryPatternSyntax n: return $"!{Pattern(subject, n.Pattern)}";
            case TypePatternSyntax t when model.GetTypeInfo(t.Type).Type is { } wanted && family.ContainsKey(wanted): return TagTest(Obj(subject), wanted);
            case DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax named } d when model.GetTypeInfo(d.Type).Type is { } wanted && family.ContainsKey(wanted):
                if (IsShared(wanted)) return SharedAs(subject, named, wanted);
                if (Shape(subject) is not { } known) throw new Unsupported(p, "`Type name` on anything but a variable, field or list element");
                var spot = AliasPath(subject);
                aliases[model.GetDeclaredSymbol(named)!] = spot;
                aliasShapes[model.GetDeclaredSymbol(named)!] = known;
                return TagTest(Atom(spot), wanted);
            default: throw new Unsupported(p, "this pattern");
        }
    }

    // ---- LINQ. Blood has no lambdas to hand to a library, so a query becomes a loop written just before the
    // statement that uses it; the statement then reads the loop's result. C# runs a query when it is read, this
    // runs it where it is written: the same thing unless the list changes in between.
    static readonly HashSet<string> LinqOps = ["Where", "Select", "ToList", "ToArray", "Any", "All", "Count", "First", "FirstOrDefault",
        "Sum", "Max", "Min", "OrderBy", "OrderByDescending", "Take", "Skip", "Distinct"];
    readonly HashSet<SyntaxNode> hoistedOpt = [];
    bool IsLinq(SyntaxNode n) => n is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax } inv
        && model.GetSymbolInfo(inv).Symbol is IMethodSymbol { ContainingType.Name: "Enumerable" } m && LinqOps.Contains(m.Name);
    static string OpName(InvocationExpressionSyntax stage) => ((MemberAccessExpressionSyntax)stage.Expression).Name.Identifier.Text;
    static ITypeSymbol SeqElem(ITypeSymbol t) => t is IArrayTypeSymbol a ? a.ElementType : ((INamedTypeSymbol)t).TypeArguments[0];

    // Writes the loops for every query in `root` that is sure to run. One behind `&&`, `||`, `??` or `?:` is left
    // alone, and Expr then stops with the line: running it early could fail where C# would never have run it.
    void Queries(ExpressionSyntax? root)
    {
        if (root == null) return;
        foreach (var q in root.DescendantNodesAndSelf(n => n is not AnonymousFunctionExpressionSyntax && !IsLinq(n)).Where(IsLinq).ToList())
        {
            var sure = true;
            for (SyntaxNode at = q; at != root && sure; at = at.Parent!)
                sure = at.Parent switch
                {
                    BinaryExpressionSyntax { OperatorToken.Text: "&&" or "||" or "??" } b => b.Left == at,
                    ConditionalExpressionSyntax c => c.Condition == at,
                    _ => true,
                };
            if (sure) Query((InvocationExpressionSyntax)q);
        }
    }

    void Query(InvocationExpressionSyntax top)
    {
        var stages = new List<InvocationExpressionSyntax>();
        ExpressionSyntax src = top;
        while (IsLinq(src)) { stages.Insert(0, (InvocationExpressionSyntax)src); src = ((MemberAccessExpressionSyntax)((InvocationExpressionSyntax)src).Expression).Expression; }
        Queries(src);
        var setSrc = IsSet(model.GetTypeInfo(src).Type);
        // dictionary.Keys and dictionary.Values are lists in Blood already
        var part = Unparen(src) is MemberAccessExpressionSyntax { Name.Identifier.Text: "Keys" or "Values" } kv && model.GetTypeInfo(kv.Expression).Type is INamedTypeSymbol dict && IsDict(dict) && !IsSet(dict)
            ? dict.TypeArguments[kv.Name.Identifier.Text == "Keys" ? 0 : 1] : null;
        if (!IsSeq(model.GetTypeInfo(src).Type) && !setSrc && part == null) throw new Unsupported(src, "a query over anything but an array, a List, a HashSet or a dictionary's Keys or Values");
        var source = setSrc ? $"{Atom(Core(Unparen(src)))}.keys()" : part != null ? Core(Unparen(src)) : Expr(src);
        var type = part ?? SeqElem(model.GetTypeInfo(src).Type!);

        ExpressionSyntax Bind(InvocationExpressionSyntax stage, string cur)
        {
            var arg = stage.ArgumentList.Arguments[0].Expression;
            var (par, body) = arg switch
            {
                SimpleLambdaExpressionSyntax { ExpressionBody: { } b } l => (l.Parameter, b),
                ParenthesizedLambdaExpressionSyntax { ExpressionBody: { } b, ParameterList.Parameters: [var one] } => (one, b),
                _ => throw new Unsupported(arg, "anything but `x => expression` in a query"),
            };
            aliases[model.GetDeclaredSymbol(par)!] = cur;
            Queries(body);
            return body;
        }
        // An element on its way into a result. A string is copied; an object would be a second reference.
        string Copy(string cur, ITypeSymbol t, bool looped) =>
            IsString(t) || t.IsTupleType ? $"{cur}.clone()"
            : IsObj(t) || IsSeq(t) || IsDict(t)
                ? looped ? $"{cur}.clone()" : throw new Unsupported(top, "a query that keeps objects that also stay in their list (an object has one owner for now; loop over the query with foreach, or select values)")
                : cur;
        string Noun(ITypeSymbol t) => TyDecl(t, top);

        for (var at = 0; at < stages.Count;)
        {
            var sort = stages.FindIndex(at, x => OpName(x) is "OrderBy" or "OrderByDescending");
            var last = sort < 0 ? stages.Count - 1 : sort;
            var id = hoists++;
            var acc = $"sangre_q{id}";
            var cur = $"sangre_e{id}";
            var before = new List<string>();
            var after = new List<string>();
            var mark = Blood.Length;
            var indent = new string(' ', depth * 4);
            // Only a foreach reads objects out of a query without keeping them.
            var looped = top.Parent is ForEachStatementSyntax
                // ...and `list.First(...).Name` only reads one member of what it found.
                || top.Parent is MemberAccessExpressionSyntax read && model.GetSymbolInfo(read).Symbol is IFieldSymbol or IPropertySymbol
                    && read.Parent is not (AssignmentExpressionSyntax or PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax);
            Line($"for {cur} in {source} {{");
            depth++;
            for (var k = at; k <= last; k++)
            {
                var stage = stages[k];
                var op = OpName(stage);
                var args = stage.ArgumentList.Arguments;
                var result = ((IMethodSymbol)model.GetSymbolInfo(stage).Symbol!).ReturnType;
                var filtered = args.Count > 0 && op is "Any" or "Count" or "First" or "FirstOrDefault";
                if (op is "Where" || filtered) Line($"if !({Expr(Bind(stage, cur))}) {{ continue }}");
                switch (op)
                {
                    case "Where":
                        break;
                    case "Select":
                        var made = Bind(stage, cur);
                        type = SeqElem(result);
                        Line($"let sangre_s{id}_{k}: {Noun(type)} = {Owned(made)}");
                        cur = $"sangre_s{id}_{k}";
                        break;
                    case "Take":
                        before.Add($"let sangre_n{id}_{k}: i32 = 0");
                        Line($"if sangre_n{id}_{k} >= {Atom(Expr(args[0].Expression))} {{ break }}");
                        Line($"sangre_n{id}_{k} += 1");
                        break;
                    case "Skip":
                        before.Add($"let sangre_n{id}_{k}: i32 = 0");
                        Line($"if sangre_n{id}_{k} < {Atom(Expr(args[0].Expression))} {{ sangre_n{id}_{k} += 1; continue }}");
                        break;
                    case "Distinct":
                        if (IsObj(type) || IsSeq(type) || IsDict(type)) throw new Unsupported(stage, "Distinct over objects");
                        before.Add($"let sangre_d{id}_{k}: Vec<{Noun(type)}> = []");
                        Line($"if sangre_d{id}_{k}.contains({cur}) {{ continue }}");
                        Line($"sangre_d{id}_{k}.push({Copy(cur, type, false)})");
                        break;
                    case "Any":
                        before.Add($"let {acc}: bool = false");
                        Line($"{acc} = true");
                        Line("break");
                        break;
                    case "All":
                        before.Add($"let {acc}: bool = true");
                        Line($"if !({Expr(Bind(stage, cur))}) {{ {acc} = false; break }}");
                        break;
                    case "Count":
                        before.Add($"let {acc}: i32 = 0");
                        Line($"{acc} += 1");
                        break;
                    case "First":
                    case "FirstOrDefault":
                        var maybe = op == "FirstOrDefault" && IsNullableType(result);
                        before.Add(maybe ? $"let {acc}: Option<{Noun(type)}> = .None" : $"let {acc}: {Noun(type)} = {Zero(type, top)}");
                        if (maybe) hoistedOpt.Add(top);
                        Line($"{acc} = {(maybe ? $".Some({Copy(cur, type, false)})" : Copy(cur, type, looped))}");
                        if (op == "First")
                        {
                            before.Add($"let sangre_f{id}: bool = false");
                            Line($"sangre_f{id} = true");
                            after.Add($"if !sangre_f{id} {{ fail SangreError {{ kind: \"InvalidOperationException\", message: \"{(args.Count > 0 ? "Sequence contains no matching element" : "Sequence contains no elements")}\" }} }}");
                        }
                        Line("break");
                        break;
                    case "Sum":
                    case "Max":
                    case "Min":
                        if (result.SpecialType is not (>= SpecialType.System_SByte and <= SpecialType.System_Double)) throw new Unsupported(stage, $"{op} over anything but numbers");
                        var value = args.Count > 0 ? Atom(Expr(Bind(stage, cur))) : cur;
                        before.Add($"let {acc}: {Noun(result)} = {Zero(result, top)}");
                        if (op == "Sum") { Line($"{acc} += {value}"); break; }
                        before.Add($"let sangre_f{id}: bool = false");
                        Line($"if !sangre_f{id} || {value} {(op == "Max" ? ">" : "<")} {acc} {{ {acc} = {value} }}");
                        Line($"sangre_f{id} = true");
                        after.Add($"if !sangre_f{id} {{ fail SangreError {{ kind: \"InvalidOperationException\", message: \"Sequence contains no elements\" }} }}");
                        break;
                    case "OrderBy":
                    case "OrderByDescending":
                        // ponytail: sorted by putting each element in its place, n*n/4 steps; a merge sort when lists get long.
                        var key = Bind(stage, cur);
                        var keyType = model.GetTypeInfo(key).Type!;
                        if (!IsString(keyType) && keyType.SpecialType is not (>= SpecialType.System_Char and <= SpecialType.System_Double)) throw new Unsupported(stage, "ordering by anything but a number or a string");
                        before.Add($"let {acc}: Vec<{Noun(type)}> = []");
                        before.Add($"let sangre_k{id}: Vec<{Noun(keyType)}> = []");
                        Line($"let sangre_key: {Noun(keyType)} = {Owned(key)}");
                        Line($"let sangre_p: u64 = sangre_k{id}.len()");
                        Line($"while sangre_p > 0 {{");
                        Line(IsString(keyType)
                            ? $"    if !(sangre_cmp_str(sangre_k{id}[sangre_p - 1], sangre_key) {(op == "OrderBy" ? ">" : "<")} 0) {{ break }}"
                            : $"    if !(sangre_k{id}[sangre_p - 1] {(op == "OrderBy" ? ">" : "<")} sangre_key) {{ break }}");
                        Line($"    sangre_p -= 1");
                        Line("}");
                        Line($"sangre_insert(mut sangre_k{id}, sangre_p, {(IsString(keyType) ? "sangre_key.clone()" : "sangre_key")})");
                        Line($"sangre_insert(mut {acc}, sangre_p, {Copy(cur, type, looped)})");
                        break;
                    default: // ToList, ToArray
                        break;
                }
            }
            // A query that ends in Where, Select, Take, Skip, Distinct, ToList or ToArray is the list of what came through.
            if (OpName(stages[last]) is "Where" or "Select" or "Take" or "Skip" or "Distinct" or "ToList" or "ToArray")
            {
                before.Add($"let {acc}: Vec<{Noun(type)}> = []");
                Line($"{acc}.push({Copy(cur, type, looped)})");
            }
            depth--;
            Line("}");
            foreach (var line in after) Line(line);
            Blood.Insert(mark, string.Concat(before.Select(line => $"{indent}{line}\n")));
            source = acc;
            at = last + 1;
            if (at == stages.Count) hoisted[top] = acc;
        }
    }

    // A value on its way into a place: Option places take null and Options as they are, and wrap the rest.
    string Stored(ExpressionSyntax e, bool opt)
    {
        if (!opt) return Owned(e);
        var u = Unparen(e);
        if (IsNull(u) || u.IsKind(SyntaxKind.DefaultLiteralExpression)) return ".None";
        if (!IsOpt(u)) return $".Some({Owned(e)})";
        var t = model.GetTypeInfo(u).Type;
        return u is IdentifierNameSyntax or MemberAccessExpressionSyntax && !(IsObj(t) || IsSeq(t) || IsDict(t)) ? $"{OptOf(u)}.clone()" : OptOf(u);
    }

    // `owner.Points++` where owner may be null: Blood cannot change a value inside an Option in place, so the object is
    // taken out before the statement and put back after it. Returns the lines that put it back.
    List<string> TakeOut(ExpressionSyntax statement)
    {
        var back = new List<string>();
        var names = new Dictionary<string, string>();
        foreach (var node in statement.DescendantNodes().OfType<ExpressionSyntax>().OrderBy(n => n.Span.Length))
        {
            if (!PassesThrough(node)) continue;
            var raw = OptOf(node);
            if (!names.TryGetValue(raw, out var name))
            {
                names[raw] = name = $"sangre_out{hoists++}";
                Line($"let {name}: {Ty(Bare(model.GetTypeInfo(node).Type!), node)} = {Unwrap(raw, model.GetTypeInfo(node).Type!, node)}");
                if (!IsShared(model.GetTypeInfo(node).Type)) back.Insert(0, $"{raw} = .Some({name})"); // a shared object was never taken out: the number is a copy
            }
            hoisted[node] = name;
        }
        return back;
    }

    // A nullable object, list or dictionary in a variable or field, with a member used on it: `owner.Points`.
    bool PassesThrough(ExpressionSyntax node)
    {
        if (node is not (IdentifierNameSyntax or MemberAccessExpressionSyntax) || !IsOpt(node) || model.GetSymbolInfo(node).Symbol is IMethodSymbol) return false;
        var t = model.GetTypeInfo(node).Type;
        if (!(IsObj(t) || IsSeq(t) || IsDict(t))) return false;
        SyntaxNode at = node;
        while (at.Parent is ParenthesizedExpressionSyntax || at.Parent is PostfixUnaryExpressionSyntax bang && bang.IsKind(SyntaxKind.SuppressNullableWarningExpression)) at = at.Parent;
        return at.Parent is MemberAccessExpressionSyntax up && up.Expression == at || at.Parent is ElementAccessExpressionSyntax el && el.Expression == at;
    }

    // A value that gets stored or returned. C# strings are immutable, so a copy means the same thing;
    // Blood would otherwise move the original away.
    string Owned(ExpressionSyntax e)
    {
        var s = Expr(e);
        var t = model.GetTypeInfo(e).Type;
        var u = Unparen(e);
        if (u is not (IdentifierNameSyntax or ElementAccessExpressionSyntax or MemberAccessExpressionSyntax) || model.GetConstantValue(e).HasValue) return s;
        if (IsString(t) || t is INamedTypeSymbol { IsTupleType: true }) return $"{s}.clone()"; // a tuple is a value: each place has its own
        if (IsShared(t)) return s; // the reference is a number: as many copies as you like
        // A local object moves to its new place. Anything else would be a second reference to an object that stays where it is.
        var movable = u is IdentifierNameSyntax && model.GetSymbolInfo(u).Symbol is ILocalSymbol l && l.DeclaringSyntaxReferences[0].GetSyntax() is not ForEachStatementSyntax && !aliases.ContainsKey(l);
        // `b = a` between two variables is always a second reference, never a move.
        if (movable && e.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax } or AssignmentExpressionSyntax { Left: IdentifierNameSyntax }) movable = false;
        if (IsObj(t) && !movable || (IsSeq(t) || IsDict(t)) && u is MemberAccessExpressionSyntax)
            throw Share(e, IsObj(t) ? t : null, $"a second reference to '{e}' (a list or dictionary has one owner; only objects can be shared)");
        if (IsObj(t) || (IsSeq(t) || IsDict(t)) && u is IdentifierNameSyntax && model.GetSymbolInfo(u).Symbol is ILocalSymbol && e.Parent is AssignmentExpressionSyntax { Left: not IdentifierNameSyntax })
        {
            // The object now lives in its new place. In C# the old name would still reach it; here it would not.
            var moved = model.GetSymbolInfo(u).Symbol;
            var later = e.FirstAncestorOrSelf<BaseMethodDeclarationSyntax>()?.DescendantNodes().OfType<IdentifierNameSyntax>()
                .FirstOrDefault(x => x.SpanStart > e.Span.End && Same2(model.GetSymbolInfo(x).Symbol, moved));
            if (later != null) throw Share(later, t, $"using '{later}' after it was put into a list or another object (use the place it went to, or do this before)");
        }
        return s;
    }

    // The first value of a tuple field. Blood wants a function there, not a tuple written out.
    readonly SortedDictionary<string, string> tupleZeros = [];
    string TupleZero(INamedTypeSymbol tuple, SyntaxNode at)
    {
        var name = "sangre_zero_" + Mangle(Ty(tuple, at));
        tupleZeros[name] = $"priv fn {name}() -> {Ty(tuple, at)} {{\n    return ({string.Join(", ", tuple.TupleElements.Select(x => Zero(x.Type, at)))})\n}}";
        return $"{name}()";
    }

    // t.Item2 or t.name: which part of the tuple it is, counted from 0
    int? TuplePart(ExpressionSyntax e) => e is MemberAccessExpressionSyntax && model.GetSymbolInfo(e).Symbol is IFieldSymbol { ContainingType.IsTupleType: true } f
        ? int.Parse((f.CorrespondingTupleField ?? f).Name[4..]) - 1 : null;

    // var (a, b) = pair;  (x, y) = (y, x);  foreach (var (k, v) in pairs): the whole tuple first, then each part to its place
    void Deconstruct(ExpressionSyntax left, string tuple, ITypeSymbol type)
    {
        var parts = left switch
        {
            DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax many } => many.Variables.Select(x => (SyntaxNode)x).ToList(),
            TupleExpressionSyntax t => t.Arguments.Select(x => (SyntaxNode)x.Expression).ToList(),
            _ => throw new Unsupported(left, "this on the left of ="),
        };
        var types = ((INamedTypeSymbol)type).TupleElements;
        for (var i = 0; i < parts.Count; i++)
        {
            var plain = types[i].Type is { SpecialType: not (SpecialType.None or SpecialType.System_String) } or { TypeKind: TypeKind.Enum } || IsShared(types[i].Type);
            var value = $"{tuple}.{i}{(plain ? "" : ".clone()")}";
            switch (parts[i])
            {
                case DiscardDesignationSyntax or IdentifierNameSyntax { Identifier.Text: "_" }: break;
                case SingleVariableDesignationSyntax one: Line($"let {Id(one.Identifier.Text)}: {Ty(types[i].Type, left)} = {value}"); break;
                case DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax one }: Line($"let {Id(one.Identifier.Text)}: {Ty(types[i].Type, left)} = {value}"); break;
                case DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax }: break;
                case ExpressionSyntax place when place is not (TupleExpressionSyntax or DeclarationExpressionSyntax): Line($"{Place(place)} = {value}"); break;
                default: throw new Unsupported(parts[i], "a tuple inside a tuple on the left of =");
            }
        }
    }

    string Place(ExpressionSyntax e) => e switch
    {
        MemberAccessExpressionSyntax part when TuplePart(part) is { } index => $"{Place(part.Expression)}.{index}",
        IdentifierNameSyntax id when model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol => Core(e),
        ElementAccessExpressionSyntax => Core(e),
        IdentifierNameSyntax or ThisExpressionSyntax or MemberAccessExpressionSyntax when e is ThisExpressionSyntax || IsData(model.GetSymbolInfo(e).Symbol) => Core(e),
        _ => throw new Unsupported(e, $"assigning to '{e}'"),
    };

    // An expression used for its side effect: assignment, ++/--, or a call.
    string Effect(ExpressionSyntax e)
    {
        switch (e)
        {
            case AssignmentExpressionSyntax a:
                var op = a.OperatorToken.Text;
                if (op is ">>>=") throw new Unsupported(a, $"'{op}'");
                if (op == "??=") return IsOpt(a.Left) ? $"if {Atom(OptOf(a.Left))}.is_none() {{ {Place(a.Left)} = .Some({Owned(a.Right)}) }}" : throw new Unsupported(a, "`??=` on something not declared with ?");
                if (IsOpt(a.Left)) return op == "=" ? $"{Place(a.Left)} = {Stored(a.Right, true)}" : throw new Unsupported(a, $"'{op}' on a value that may be null");
                var tt = model.GetTypeInfo(a.Left).Type;
                if (DictSlot(a.Left) is { } ds)
                    return $"let _ = {ds.Map}.replace({ds.Key}, {(op == "=" ? Owned(a.Right) : $"{ds.Get} {op[..^1]} {Atom(Expr(a.Right))}")})";
                if (op == "=") return $"{Place(a.Left)} = {Owned(a.Right)}";
                if (IsString(tt)) return op == "+=" ? $"{Place(a.Left)}.push({(IsString(model.GetTypeInfo(a.Right).Type) ? Str(a.Right) : $"\"{Parts(a.Right)}\"")})" : throw new Unsupported(a, $"'{op}' on strings");
                var right = Expr(a.Right);
                // C# narrows the result of a compound assignment back to the target type; Blood needs both sides equal.
                if (!model.GetConstantValue(a.Right).HasValue && !Same(tt, model.GetTypeInfo(a.Right).ConvertedType))
                    right = $"({right}).to_{Ty(tt, a)}()";
                return $"{Place(a.Left)} {op} {right}";
            case PostfixUnaryExpressionSyntax or PrefixUnaryExpressionSyntax when (e as PostfixUnaryExpressionSyntax)?.OperatorToken.Text is "++" or "--" || (e as PrefixUnaryExpressionSyntax)?.OperatorToken.Text is "++" or "--":
                var counted = e is PostfixUnaryExpressionSyntax post ? post.Operand : ((PrefixUnaryExpressionSyntax)e).Operand;
                var sign = e is PostfixUnaryExpressionSyntax post2 ? post2.OperatorToken.Text[0] : ((PrefixUnaryExpressionSyntax)e).OperatorToken.Text[0];
                return DictSlot(counted) is { } slot ? $"let _ = {slot.Map}.replace({slot.Key}, {slot.Get} {sign} 1)" : $"{Place(counted)} {sign}= 1";
            case InvocationExpressionSyntax inv when model.GetSymbolInfo(inv).Symbol is IMethodSymbol { ContainingType: { Name: "Assert", ContainingNamespace.Name: "Sangre" or "Xunit" } } check:
                var where = $"{inv.SyntaxTree.FilePath}({inv.GetLocation().GetLineSpan().StartLinePosition.Line + 1})";
                var given = inv.ArgumentList.Arguments.Select(x => Owned(x.Expression)).ToList();
                return check.Name switch
                {
                    "Equal" => $"{{ let sangre_want = {given[0]}; let sangre_got = {given[1]}; if sangre_want != sangre_got {{ fail SangreError {{ kind: \"Exception\", message: \"{where}: expected ${{sangre_want}}, got ${{sangre_got}}\" }} }} }}",
                    "True" => $"if !({given[0]}) {{ fail SangreError {{ kind: \"Exception\", message: \"{where}: expected true, got false\" }} }}",
                    "False" => $"if {given[0]} {{ fail SangreError {{ kind: \"Exception\", message: \"{where}: expected false, got true\" }} }}",
                    _ => throw new Unsupported(inv, $"Assert.{check.Name}"),
                };
            case InvocationExpressionSyntax inv when IsConsole(inv):
                var arguments = inv.ArgumentList.Arguments;
                if (arguments.Count > 1) throw new Unsupported(inv, "Console output with a format string and arguments");
                var newline = ((IMethodSymbol)model.GetSymbolInfo(inv).Symbol!).Name == "WriteLine" ? "\\n" : "";
                return $"std.sys.Stdio.write_out(\"{(arguments.Count == 1 ? Parts(arguments[0].Expression) : "")}{newline}\")?";
            case InvocationExpressionSyntax inv:
                return model.GetTypeInfo(inv).Type?.SpecialType == SpecialType.System_Void ? Expr(inv) : $"let _ = {Expr(inv)}";
            default:
                throw new Unsupported(e, $"'{e.Kind()}' as a statement");
        }
    }

    // d[key] as the target of a write: the map, an owned key, and the read of the current value.
    (string Map, string Key, string Get)? DictSlot(ExpressionSyntax e) =>
        Unparen(e) is ElementAccessExpressionSyntax { ArgumentList.Arguments: [var k] } el && IsDict(model.GetTypeInfo(el.Expression).Type)
            ? (Atom(Expr(el.Expression)), Owned(k.Expression), Core(el)) : null;

    // Wrap anything that is not obviously a single term, so C# and Blood precedence never have to agree.
    static string Atom(string s) => s.All(c => char.IsLetterOrDigit(c) || c is '_' or '.' or '#') || IsCall(s) ? s : $"({s})";
    static bool IsCall(string s)
    {
        if (!s.EndsWith(')')) return false;
        var open = s.IndexOf('(');
        if (open <= 0 || !s[..open].All(c => char.IsLetterOrDigit(c) || c is '_' or '.' or '#')) return false;
        var d = 0;
        for (var i = open; i < s.Length; i++) { if (s[i] == '(') d++; else if (s[i] == ')' && --d == 0) return i == s.Length - 1; }
        return false;
    }

    string Expr(ExpressionSyntax e)
    {
        var info = model.GetTypeInfo(e);
        var bare = Unparen(e);
        if (hoisted.TryGetValue(bare, out var taken) && !hoistedOpt.Contains(bare)) return taken;
        if (fnOf.TryGetValue(bare, out var fnValue)) return FnMake(fnValue);
        if (FnCall(bare) is { } fnShape) return FnInvoke((InvocationExpressionSyntax)bare, fnShape);
        if (IsNull(bare)) throw new Unsupported(e, "null here (only something declared with ?, such as `string? name`, can be null)");
        if (IsOpt(bare))
        {
            // Changing the copy that Unwrap makes would be lost; a statement of its own takes the object out and puts it back.
            if (PassesThrough(bare) && Root(bare) is var root && bare.Ancestors().TakeWhile(x => x is not StatementSyntax).Any(x => TouchedDirect(x).Any(r => r.This == root.This && SymbolEqualityComparer.Default.Equals(r.Var, root.Var))))
                throw new Unsupported(e, $"changing '{bare}', which may be null, inside a condition or a larger expression (do it in a statement of its own)");
            return Unwrap(OptOf(bare), info.Type ?? info.ConvertedType!, e);
        }
        if (model.GetSymbolInfo(Unparen(e)).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } member) return $"{member.ContainingType.Name}.{member.Name}";
        var constant = model.GetConstantValue(e);
        if (constant is { HasValue: true, Value: not null }) return Constant(constant.Value, info.ConvertedType ?? info.Type!, e);
        var s = Core(e);
        // C# converts implicitly (int -> long, int -> double ...); Blood wants it spelled out.
        var target = info.ConvertedType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } lifted ? lifted.TypeArguments[0] : info.ConvertedType;
        // a HashSet read as a sequence (string.Join, LINQ, a foreach elsewhere): its items, in order
        if (IsSet(info.Type) && !IsSet(target)) return $"{Atom(s)}.keys()";
        if (info.Type != null && target != null && !Same(info.Type, target) && !IsSeq(info.Type) && !IsNullableType(info.Type) && !IsObj(info.Type) && !info.Type.IsTupleType
            && e is not ParenthesizedExpressionSyntax)   // what is inside the brackets is converted already
            s = $"{Atom(s)}.to_{Ty(target, e)}()";
        return s;
    }

    static string Escape(string s)
    {
        var b = new StringBuilder();
        foreach (var c in s)
            b.Append(c switch { '\\' => "\\\\", '"' => "\\\"", '$' => "$$", '\n' => "\\n", '\r' => "\\r", '\t' => "\\t", _ => c.ToString() });
        return b.ToString();
    }

    static string Constant(object value, ITypeSymbol type, SyntaxNode at)
    {
        if (value is string str) return $"\"{Escape(str)}\"";
        if (value is char ch) return $"\"{Escape(ch.ToString())}\""; // ponytail: a char is a one-letter string; only useful as an argument
        var s = value switch
        {
            bool b => b ? "true" : "false",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => throw new Unsupported(at, $"constant '{value}'"),
        };
        // ponytail: NaN and infinity are not handled; a number .NET writes as 1E-06 goes through decimal, so one beyond decimal's range stops here.
        if (s.Contains('E')) s = Convert.ToDecimal(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
        if (type.SpecialType is SpecialType.System_Single or SpecialType.System_Double && !s.Contains('.')) s += ".0";
        return s;
    }

    // The inside of a Blood string literal that renders `e` the way C# would print it.
    string Parts(ExpressionSyntax e)
    {
        e = Unparen(e);
        // an enum prints as the name of its value, as in C#
        if (model.GetTypeInfo(e).Type is INamedTypeSymbol { TypeKind: TypeKind.Enum } en)
            return model.GetSymbolInfo(e).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } named ? named.Name
                : $"${{match {Core(e)} {{ {string.Join(", ", en.GetMembers().OfType<IFieldSymbol>().Select(m => $".{m.Name} => \"{m.Name}\""))} }}}}";
        var constant = model.GetConstantValue(e);
        if (constant is { HasValue: true, Value: not null })
            return Escape(constant.Value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : constant.Value.ToString()!);
        var type = model.GetTypeInfo(e).Type;
        if (e is InterpolatedStringExpressionSyntax interp)
            return string.Concat(interp.Contents.Select(c => c switch
            {
                InterpolatedStringTextSyntax text => Escape(text.TextToken.ValueText.Replace("{{", "{").Replace("}}", "}")),   // {{ is how C# writes one brace here
                InterpolationSyntax { AlignmentClause: null, FormatClause: null } hole => Parts(hole.Expression),
                _ => throw new Unsupported(c, "format or alignment in string interpolation"),
            }));
        if (e is BinaryExpressionSyntax { OperatorToken.Text: "+" } cat && IsString(type)) return Parts(cat.Left) + Parts(cat.Right);
        if (hoisted.ContainsKey(e) && !IsLinq(e)) return $"${{{Expr(e)}}}";
        if (IsOpt(e)) // null prints as nothing
            return type != null && Bare(type).SpecialType is SpecialType.System_String or SpecialType.System_Int32 or SpecialType.System_Int64
                ? $"${{match {OptOf(e)} {{ .Some(sangre_v) => \"${{sangre_v}}\", .None => \"\" }}}}"
                : throw new Unsupported(e, "a value that may be null in a string, unless it is a string or a whole number");
        var value = hoisted.TryGetValue(e, out var asked) ? asked : Core(e); // no implicit conversion: C# boxes the value here, Blood formats it directly
        return type?.SpecialType switch
        {
            _ when IsBuilder(type) => $"${{{value}}}",
            SpecialType.System_Boolean => $"${{if {value} {{ \"True\" }} else {{ \"False\" }}}}",
            SpecialType.System_Single or SpecialType.System_Double => Num(value),
            SpecialType.None when type is { TypeKind: TypeKind.Class or TypeKind.Struct } || IsSeq(type) => throw new Unsupported(e, "an object or list in a string (print its fields)"),
            _ when Ty(type, e) is not null => $"${{{value}}}", // Ty rejects types we cannot print
            _ => throw new Unsupported(e, "this value in a string"),
        };
    }

    string Num(string value) { return $"${{sangre_num(\"${{{value}}}\")}}"; }

    // A Blood expression of type str.
    string Str(ExpressionSyntax e) => IsString(model.GetTypeInfo(e).Type) && Unparen(e) is IdentifierNameSyntax or ElementAccessExpressionSyntax or InvocationExpressionSyntax
        ? Expr(e) : $"\"{Parts(e)}\"";

    string Index(ExpressionSyntax e) => model.GetConstantValue(e).HasValue ? Expr(e) : $"{Atom(Expr(e))}.to_u64()";

    string Core(ExpressionSyntax e)
    {
        if (fnOf.TryGetValue(e, out var fnValue)) return FnMake(fnValue);
        if (FnCall(e) is { } fnShape) return FnInvoke((InvocationExpressionSyntax)e, fnShape);
        if (e is MemberAccessExpressionSyntax part && TuplePart(part) is { } index) return $"{Atom(Expr(part.Expression))}.{index}";
        switch (e)
        {
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Message", Expression: IdentifierNameSyntax ex } when caught.TryGetValue(model.GetSymbolInfo(ex).Symbol!, out var held):
                return held.Message;
            case BinaryExpressionSyntax { OperatorToken.Text: "is" } isA when model.GetTypeInfo(isA.Right).Type is { } wanted && family.ContainsKey(wanted):
                return TagTest(Obj(isA.Left), wanted);
            case IsPatternExpressionSyntax { Pattern: DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax named } dp } isP when model.GetTypeInfo(dp.Type).Type is { } wanted && family.ContainsKey(wanted):
                // `shape is Circle c`: c is a second name for the same object
                if (IsShared(wanted)) return SharedAs(isP.Expression, named, wanted);
                if (Shape(isP.Expression) is not { } known) throw new Unsupported(isP, "`is Type name` on anything but a variable, field or list element");
                var spot = AliasPath(isP.Expression);
                aliases[model.GetDeclaredSymbol(named)!] = spot;
                aliasShapes[model.GetDeclaredSymbol(named)!] = known;
                return TagTest(Atom(spot), wanted);
            case IsPatternExpressionSyntax { Pattern: TypePatternSyntax tp } isT when model.GetTypeInfo(tp.Type).Type is { } wanted && family.ContainsKey(wanted):
                return TagTest(Obj(isT.Expression), wanted);
            case IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax { Expression: var named } } isC when model.GetSymbolInfo(named).Symbol is INamedTypeSymbol wanted && family.ContainsKey(wanted):
                return TagTest(Obj(isC.Expression), wanted);
            case CastExpressionSyntax toClass when model.GetTypeInfo(toClass.Type).Type is { } wanted && family.ContainsKey(wanted):
                return Expr(toClass.Expression); // the object is the same one; C# would throw InvalidCastException on the wrong class
            case BinaryExpressionSyntax { OperatorToken.Text: "??" } co when IsOpt(co.Left) && !IsOpt(co.Right):
                return $"({OptOf(co.Left)} ?? {Owned(co.Right)})";
            case BinaryExpressionSyntax { OperatorToken.Text: "==" or "!=" } eq when IsOpt(eq.Left) || IsOpt(eq.Right):
                if (IsNull(eq.Left) || IsNull(eq.Right))
                {
                    var other = IsNull(eq.Left) ? eq.Right : eq.Left;
                    var same = eq.OperatorToken.Text == "==";
                    return IsNull(other) ? (same ? "true" : "false") : $"{Atom(OptOf(other))}.{(same ? "is_none" : "is_some")}()";
                }
                // `.Some(x)` on its own has no type to name: Option.Some(x) does
                string Side(ExpressionSyntax x) => IsOpt(x) ? Stored(x, true) : $"Option.Some({Owned(x)})";
                return $"({Side(eq.Left)} {eq.OperatorToken.Text} {Side(eq.Right)})";
            case BinaryExpressionSyntax { OperatorToken.Text: "==" or "!=" } never when IsNull(never.Left) || IsNull(never.Right):
                return never.OperatorToken.Text == "==" ? "false" : "true"; // something that cannot be null, compared with null
            case IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax { Expression: var nothing } } isNull when IsNull(nothing):
                return IsOpt(isNull.Expression) ? $"{Atom(OptOf(isNull.Expression))}.is_none()" : "false";
            case IsPatternExpressionSyntax { Pattern: UnaryPatternSyntax { Pattern: ConstantPatternSyntax { Expression: var nothing } } } isSome when IsNull(nothing):
                return IsOpt(isSome.Expression) ? $"{Atom(OptOf(isSome.Expression))}.is_some()" : "true";
            case PostfixUnaryExpressionSyntax sure when sure.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                return Expr(sure.Operand);
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "HasValue" } has when IsOpt(has.Expression):
                return $"{Atom(OptOf(has.Expression))}.is_some()";
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Value" } val when IsOpt(val.Expression) && model.GetTypeInfo(val.Expression).Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T }:
                return Unwrap(OptOf(val.Expression), model.GetTypeInfo(val).Type!, val);
            case InvocationExpressionSyntax { Expression: IdentifierNameSyntax held } run when model.GetSymbolInfo(held).Symbol is ILocalSymbol fnVar && lambdas.TryGetValue(fnVar, out var lambda0):
                return Inline(run, lambda0);
            case SwitchExpressionSyntax sx:
            {
                if (Unparen(sx.GoverningExpression) is not (IdentifierNameSyntax or MemberAccessExpressionSyntax)) throw new Unsupported(sx, "a switch expression on anything but a variable or a field");
                if (sx.Arms.Last() is not { Pattern: DiscardPatternSyntax, WhenClause: null }) throw new Unsupported(sx, "a switch expression whose last arm is not `_ => value`");
                var chain = string.Concat(sx.Arms.Take(sx.Arms.Count - 1).Select(arm =>
                {
                    var test = Pattern(sx.GoverningExpression, arm.Pattern) + (arm.WhenClause != null ? $" && {Atom(Expr(arm.WhenClause.Condition))}" : "");
                    return $"if {test} {{ {Owned(arm.Expression)} }} else ";
                }));
                return $"({chain}{{ {Owned(sx.Arms.Last().Expression)} }})";
            }
            case IsPatternExpressionSyntax { Pattern: RelationalPatternSyntax or BinaryPatternSyntax or ParenthesizedPatternSyntax or UnaryPatternSyntax { Pattern: not ConstantPatternSyntax { Expression: LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression } } } or ConstantPatternSyntax { Expression: LiteralExpressionSyntax { RawKind: not (int)SyntaxKind.NullLiteralExpression } } } ip:
                return Pattern(ip.Expression, ip.Pattern);
            case BaseObjectCreationExpressionSyntax text when IsBuilder(model.GetTypeInfo(text).Type):
                return text.ArgumentList is { Arguments: [var start] } ? Owned(start.Expression) : "\"\"";
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Length" } size when IsBuilder(model.GetTypeInfo(size.Expression).Type):
                return $"{Atom(Expr(size.Expression))}.len().to_i32()";
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax built } textCall when IsBuilder(model.GetTypeInfo(built.Expression).Type):
            {
                if (built.Name.Identifier.Text == "ToString") return $"{Atom(Expr(built.Expression))}.clone()";
                // sb.Append(a).AppendLine(b): one push after another, on the builder at the start of the chain
                var steps = new List<string>();
                ExpressionSyntax at = textCall;
                while (at is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax link } step && IsBuilder(model.GetTypeInfo(link.Expression).Type))
                {
                    var given = step.ArgumentList.Arguments;
                    steps.InsertRange(0, link.Name.Identifier.Text switch
                    {
                        "Append" when given.Count == 1 => [$".push({Str(given[0].Expression)})"],
                        "AppendLine" when given.Count == 0 => [".push(\"\\n\")"],
                        "AppendLine" when given.Count == 1 => [$".push({Str(given[0].Expression)})", ".push(\"\\n\")"],
                        "Clear" => [" = \"\""],
                        var other => throw new Unsupported(step, $"StringBuilder.{other}"),
                    });
                    at = link.Expression;
                }
                var builder = Place(at);
                return steps.Count == 1 ? builder + steps[0] : $"{{ {string.Join("; ", steps.Select(x => builder + x))} }}";
            }
            case InvocationExpressionSyntax query when IsLinq(query):
                throw new Unsupported(e, "a query in this place (give its result a name first: `var found = list.Where(...).ToList();`)");
            case IdentifierNameSyntax ex when model.GetSymbolInfo(ex).Symbol is ILocalSymbol exLocal && caught.ContainsKey(exLocal):
                throw new Unsupported(e, "a caught exception used for anything but .Message or `throw`");
            case BinaryExpressionSyntax { OperatorToken.Text: "??", Left: InvocationExpressionSyntax env } orElse
                when model.GetSymbolInfo(env).Symbol is IMethodSymbol { Name: "GetEnvironmentVariable", ContainingType.Name: "Environment" }:
                return $"(match std.sys.Env.var({Expr(env.ArgumentList.Arguments[0].Expression)}) {{ .Some(sangre_set) => sangre_set, .None => {Expr(orElse.Right)} }})";
            case ParenthesizedExpressionSyntax p:
                return Expr(p.Expression);
            case IdentifierNameSyntax id when model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol:
                return aliases.TryGetValue(model.GetSymbolInfo(id).Symbol!, out var place) ? place : Id(id.Identifier.Text);
            case ThisExpressionSyntax:
                if (structThis && IsShared(thisType) && e.Parent is not MemberAccessExpressionSyntax) throw new Unsupported(e, "`this` handed on from the constructor of a class whose objects are shared (do it after `new`)");
                return "this";
            case IdentifierNameSyntax id when IsData(model.GetSymbolInfo(id).Symbol): // a field without `this.`
                return $"{ThisDot}{Id(Field(model.GetSymbolInfo(id).Symbol!))}";
            case IdentifierNameSyntax id when IsComputed(model.GetSymbolInfo(id).Symbol):
                return Member("this", thisType, model.GetSymbolInfo(id).Symbol!, id);
            case MemberAccessExpressionSyntax prop when IsComputed(model.GetSymbolInfo(prop).Symbol):
                return Member(Atom(Expr(prop.Expression)), model.GetTypeInfo(prop.Expression).Type, model.GetSymbolInfo(prop).Symbol!, prop);
            case InterpolatedStringExpressionSyntax:
            case BinaryExpressionSyntax { OperatorToken.Text: "+" } when IsString(model.GetTypeInfo(e).Type):
                return $"\"{Parts(e)}\"";
            case BinaryExpressionSyntax b:
                var op = b.OperatorToken.Text;
                if (op is not ("+" or "-" or "*" or "/" or "%" or "==" or "!=" or "<" or "<=" or ">" or ">=" or "&&" or "||" or "&" or "|" or "^" or "<<" or ">>"))
                    throw new Unsupported(b, $"operator '{op}'");
                var right = Atom(Expr(b.Right));
                // Blood wants the shift count in the type of the value being shifted.
                if (op is "<<" or ">>" && !model.GetConstantValue(b.Right).HasValue && !Same(model.GetTypeInfo(b.Right).Type, model.GetTypeInfo(b.Left).ConvertedType))
                    right = $"{right}.to_{Ty(model.GetTypeInfo(b.Left).ConvertedType, b)}()";
                return $"{Atom(Expr(b.Left))} {op} {right}";
            case PrefixUnaryExpressionSyntax u when u.OperatorToken.Text is "-" or "!":
                return u.OperatorToken.Text + Atom(Expr(u.Operand));
            case PrefixUnaryExpressionSyntax u when u.OperatorToken.Text is "+":
                return Expr(u.Operand);
            case CastExpressionSyntax c:
                var inner = Expr(c.Expression);
                var to = model.GetTypeInfo(c).Type;
                return Same(model.GetTypeInfo(c.Expression).ConvertedType, to) ? inner : $"{Atom(inner)}.to_{Ty(to, c)}()";
            case ConditionalExpressionSyntax c:
                return $"if {Expr(c.Condition)} {{ {Owned(c.WhenTrue)} }} else {{ {Owned(c.WhenFalse)} }}";
            case MemberAccessExpressionSyntax carried when IsValue(model.GetTypeInfo(carried.Expression).Type):
                return $"{Atom(Expr(carried.Expression))}.{carried.Name.Identifier.Text.ToLowerInvariant()}";
            case MemberAccessExpressionSyntax field when model.GetSymbolInfo(field).Symbol is { } fs && IsData(fs):
                return $"{Obj(field.Expression)}.{Id(Field(fs))}";
            case BaseObjectCreationExpressionSyntax carriedNew when IsValue(model.GetTypeInfo(carriedNew).Type):
                return "SangreMsg { " + string.Join(", ", (carriedNew.Initializer?.Expressions ?? default).Select(x => x is AssignmentExpressionSyntax { Left: IdentifierNameSyntax f } set
                    ? $"{f.Identifier.Text.ToLowerInvariant()}: {Owned(set.Right)}" : throw new Unsupported(x, "this initializer"))) + " }";
            case BaseObjectCreationExpressionSyntax made0 when model.GetSymbolInfo(made0).Symbol is IMethodSymbol { IsImplicitlyDeclared: false } declared && Mine(declared):
                var ctorMade = $"{TypeName(declared.ContainingType)}.{Fn(declared, "create")}({Heap(declared, made0.ArgumentList!.Arguments.Count > 0)}{Args(declared, made0.ArgumentList!)}){(Fails(declared) ? "?" : "")}";
                if (made0.Initializer != null)
                {
                    // new T(args) { A = 1 }: the constructor first, then the fields, as C# does
                    var later = made0.Initializer.Expressions.Select(x => x is AssignmentExpressionSyntax { Left: IdentifierNameSyntax f } set && IsData(model.GetSymbolInfo(f).Symbol)
                        ? $"sangre_new.{Id(Field(model.GetSymbolInfo(f).Symbol!))} = {Stored(set.Right, IsOptSym(model.GetSymbolInfo(f).Symbol))}; " : throw new Unsupported(x, "this initializer"));
                    ctorMade = $"{{ let sangre_new: {TypeName(declared.ContainingType)} = {ctorMade}; {string.Concat(later)}sangre_new }}";
                }
                return Made(declared.ContainingType, ctorMade);
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 } } oc when model.GetTypeInfo(oc).Type is { TypeKind: TypeKind.Struct or TypeKind.Class } made && Mine(made):
                var sets = (oc.Initializer?.Expressions ?? default).Select(x => x is AssignmentExpressionSyntax { Left: IdentifierNameSyntax f } set
                    ? (Id(Field(model.GetSymbolInfo(f).Symbol!)), Stored(set.Right, IsOptSym(model.GetSymbolInfo(f).Symbol))) : throw new Unsupported(x, "this initializer"));
                return Made(made, Literal((INamedTypeSymbol)made, sets.ToDictionary(x => x.Item1, x => x.Item2)));
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Length" } len
                when model.GetTypeInfo(len.Expression).Type is var lt && (lt is IArrayTypeSymbol or { SpecialType: SpecialType.System_String } || IsSpan(lt)):
                // ponytail: for strings this counts UTF-8 bytes, C# counts UTF-16 units; same for ASCII.
                return $"{Atom(Expr(len.Expression))}.len().to_i32()";
            case TupleExpressionSyntax tuple:
                return $"({string.Join(", ", tuple.Arguments.Select(x => Owned(x.Expression)))})";
            // string.Join(", ", numbers): each item as text first
            case InvocationExpressionSyntax { ArgumentList.Arguments: [var sep, var joined] } join when model.GetSymbolInfo(join).Symbol is IMethodSymbol { Name: "Join", ContainingType.SpecialType: SpecialType.System_String }
                && model.GetTypeInfo(joined.Expression).Type is var jt && (jt is IArrayTypeSymbol || jt is INamedTypeSymbol { TypeArguments.Length: 1 }) && SeqElem(jt!) is { SpecialType: not (SpecialType.System_String or SpecialType.None) } je:
            {
                var text = je.SpecialType switch
                {
                    SpecialType.System_Double or SpecialType.System_Single => Num("sangre_j"),
                    SpecialType.System_Boolean => "${if sangre_j { \"True\" } else { \"False\" }}",
                    SpecialType.System_Char => throw new Unsupported(join, "string.Join over chars"),
                    _ => "${sangre_j}",
                };
                return $"{{ let sangre_js: Vec<str> = Vec.new<str>(); for sangre_j in {Expr(joined.Expression)} {{ sangre_js.push(\"{text}\") }}; std.text.join(sangre_js, {Expr(sep.Expression)}) }}";
            }
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 }, Initializer: { } items } sn when IsSet(model.GetTypeInfo(sn).Type):
                return $"sangre_set_of({List(items.Expressions)})";
            case BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var from], Initializer: null } sn when IsSet(model.GetTypeInfo(sn).Type):
                return IsSet(model.GetTypeInfo(from.Expression).Type) ? $"{Atom(Core(Unparen(from.Expression)))}.clone()" : IsSeq(model.GetTypeInfo(from.Expression).Type) ? $"sangre_set_of({Expr(from.Expression)})" : throw new Unsupported(sn, "a HashSet from anything but a list, an array or another HashSet");
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax sm } si when IsSet(model.GetTypeInfo(sm.Expression).Type):
            {
                var set = Atom(Expr(sm.Expression));
                var sa = si.ArgumentList.Arguments.Select(x => x.Expression).ToList();
                string Others() => IsSet(model.GetTypeInfo(sa[0]).Type) ? Expr(sa[0]) : IsSeq(model.GetTypeInfo(sa[0]).Type) ? Expr(sa[0]) : throw new Unsupported(si, $"HashSet.{sm.Name.Identifier.Text} with anything but a list, an array or a HashSet");
                return sm.Name.Identifier.Text switch
                {
                    "Add" => $"sangre_dict_try_add(mut {set}, {Owned(sa[0])}, true)",
                    "Contains" => $"{set}.contains({Expr(sa[0])})",
                    "Remove" => $"sangre_dict_remove(mut {set}, {Expr(sa[0])})",
                    "Clear" => $"{set}.clear()",
                    "UnionWith" => $"sangre_set_union(mut {set}, {Others()})",
                    "ExceptWith" => $"sangre_set_except(mut {set}, {Others()})",
                    "IntersectWith" => $"sangre_set_intersect(mut {set}, {Others()})",
                    "Overlaps" => $"sangre_set_count({set}, {Others()}) > 0",
                    "IsSubsetOf" => $"sangre_set_count({set}, {Others()}) == {set}.len()",
                    "SetEquals" => $"sangre_set_equals({set}, {Others()})",
                    var other => throw new Unsupported(si, $"HashSet.{other}"),
                };
            }
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Count" } dn when IsDict(model.GetTypeInfo(dn.Expression).Type):
                return $"{Atom(Expr(dn.Expression))}.len().to_i32()";
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Keys" or "Values" } kv when IsDict(model.GetTypeInfo(kv.Expression).Type):
                return $"{Atom(Expr(kv.Expression))}.{kv.Name.Identifier.Text.ToLowerInvariant()}()";
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Key" or "Value" } pair when model.GetTypeInfo(pair.Expression).Type is { Name: "KeyValuePair" }:
                return $"{Atom(Expr(pair.Expression))}.{(pair.Name.Identifier.Text == "Key" ? 0 : 1)}";
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 }, Initializer: null } dc when IsDict(model.GetTypeInfo(dc).Type):
                return $"std.OrderedMap.new{DictArgs(model.GetTypeInfo(dc).Type!, dc)}()";
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 }, Initializer: { } filled } dn when IsDict(model.GetTypeInfo(dn).Type):
            {
                // new Dictionary<string, int> { ["a"] = 1, { "b", 2 } }
                var pairs = filled.Expressions.Select(x => x switch
                {
                    AssignmentExpressionSyntax { Left: ImplicitElementAccessSyntax { ArgumentList.Arguments: [var k] } } set => (Owned(k.Expression), Owned(set.Right)),
                    InitializerExpressionSyntax { Expressions: [var k, var v] } => (Owned(k), Owned(v)),
                    _ => throw new Unsupported(x, "this dictionary entry"),
                }).ToList();
                return $"sangre_dict_of{DictArgs(model.GetTypeInfo(dn).Type!, dn)}([{string.Join(", ", pairs.Select(x => x.Item1))}], [{string.Join(", ", pairs.Select(x => x.Item2))}])";
            }
            case ElementAccessExpressionSyntax { ArgumentList.Arguments: [var dk] } de when IsDict(model.GetTypeInfo(de.Expression).Type):
                return $"sangre_dict_get({Atom(Expr(de.Expression))}, {Expr(dk.Expression)})";
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax dm } di when IsDict(model.GetTypeInfo(dm.Expression).Type):
                // GetValueOrDefault is declared on IReadOnlyDictionary: the dictionary itself is what Blood gets
                var dict = Atom(IsDict(model.GetTypeInfo(dm.Expression).ConvertedType) ? Expr(dm.Expression) : Core(Unparen(dm.Expression)));
                var da = di.ArgumentList.Arguments.Select(x => x.Expression).ToList();
                return dm.Name.Identifier.Text switch
                {
                    "Add" => $"sangre_dict_add(mut {dict}, {Owned(da[0])}, {Owned(da[1])})",
                    "ContainsKey" => $"{dict}.contains({Expr(da[0])})",
                    "Remove" when da.Count == 1 => $"sangre_dict_remove(mut {dict}, {Expr(da[0])})",
                    "Clear" => $"{dict}.clear()",
                    "TryAdd" => $"sangre_dict_try_add(mut {dict}, {Owned(da[0])}, {Owned(da[1])})",
                    "ContainsValue" => $"{dict}.values().contains({Expr(da[0])})",
                    "TryGetValue" => $"sangre_dict_try({dict}, {Expr(da[0])}, mut {Id(da[1] is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax made } ? made.Identifier.Text : da[1].ToString())})",
                    "GetValueOrDefault" when da.Count == 2 => $"sangre_dict_or({dict}, {Expr(da[0])}, {Owned(da[1])})",
                    "GetValueOrDefault" when ((INamedTypeSymbol)model.GetTypeInfo(dm.Expression).Type!).TypeArguments[1] is { IsValueType: true } held => $"sangre_dict_or({dict}, {Expr(da[0])}, {Zero(held, di)})",
                    var other => throw new Unsupported(di, $"Dictionary.{other}"),
                };
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "ToString" } ts, ArgumentList.Arguments.Count: 0 }
                when model.GetTypeInfo(ts.Expression).Type is { SpecialType: not SpecialType.None }:
                return $"\"{Parts(ts.Expression)}\"";
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Count" } cnt when IsList(model.GetTypeInfo(cnt.Expression).Type):
                return $"{Atom(Expr(cnt.Expression))}.len().to_i32()";
            case BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [var from], Initializer: null } copy when IsList(model.GetTypeInfo(copy).Type) && IsSeq(model.GetTypeInfo(from.Expression).Type):
                return $"{Atom(Expr(from.Expression))}.clone()"; // new List<T>(other): a list of its own with the same items
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 } } lc when IsList(model.GetTypeInfo(lc).Type):
                return lc.Initializer != null ? List(lc.Initializer.Expressions) : $"Vec.new<{Ty(((INamedTypeSymbol)model.GetTypeInfo(lc).Type!).TypeArguments[0], lc)}>()";
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax lm } li when IsList(model.GetTypeInfo(lm.Expression).Type):
                var list = Atom(Expr(lm.Expression));
                var la = li.ArgumentList.Arguments.Select(x => x.Expression).ToList();
                return lm.Name.Identifier.Text switch
                {
                    // a list inside a shared object, and an item that changes the heap while it is made: the item first
                    "Add" when list.Contains("sangre_heap") && Owned(la[0]) is var item && item.Contains("mut sangre_heap") => $"{{ let sangre_item: {TyDecl(((INamedTypeSymbol)model.GetTypeInfo(lm.Expression).Type!).TypeArguments[0], li)} = {item}; {list}.push(sangre_item) }}",
                    "Add" => $"{list}.push({Owned(la[0])})",
                    "Clear" => $"{list}.clear()",
                    "Reverse" when la.Count == 0 => $"{list}.reverse()",
                    "Sort" when la.Count == 0 && IsString(((INamedTypeSymbol)model.GetTypeInfo(lm.Expression).Type!).TypeArguments[0]) => $"sangre_sort_str(mut {list})",
                    "Sort" when la.Count == 0 => $"{list}.sort()",
                    "Contains" => $"{list}.contains({Expr(la[0])})",
                    "IndexOf" when la.Count == 1 => $"sangre_index_of({list}, {Expr(la[0])})",
                    "Insert" => $"sangre_insert(mut {list}, {Index(la[0])}, {Owned(la[1])})",
                    "RemoveAt" => $"sangre_remove_at(mut {list}, {Index(la[0])})",
                    "Remove" => $"sangre_remove(mut {list}, {Expr(la[0])})",
                    var other => throw new Unsupported(li, $"List.{other}"),
                };
            case ElementAccessExpressionSyntax { ArgumentList.Arguments.Count: 1 } el when IsSeq(model.GetTypeInfo(el.Expression).Type):
                return $"{Atom(Expr(el.Expression))}[{Index(el.ArgumentList.Arguments[0].Expression)}]";
            case ArrayCreationExpressionSyntax { Initializer: null } ac when ac.Type.RankSpecifiers is [{ Sizes: [var size] }]:
                var elem = ((IArrayTypeSymbol)model.GetTypeInfo(ac).Type!).ElementType;
                var zero = elem.SpecialType switch { SpecialType.System_String => "\"\"", SpecialType.System_Boolean => "false", SpecialType.System_Single or SpecialType.System_Double => "0.0", _ => "0" };
                return $"Vec.filled<{Ty(elem, ac)}>({Index(size)}, {zero})"; // ponytail: a new string[] holds "" where C# holds null
            case ArrayCreationExpressionSyntax { Initializer: { } init }:
                return List(init.Expressions);
            case ImplicitArrayCreationExpressionSyntax ia:
                return List(ia.Initializer.Expressions);
            case InitializerExpressionSyntax init when init.IsKind(SyntaxKind.ArrayInitializerExpression):
                return List(init.Expressions);
            case CollectionExpressionSyntax col when col.Elements.All(x => x is ExpressionElementSyntax):
                return List(col.Elements.Select(x => ((ExpressionElementSyntax)x).Expression));
            case InvocationExpressionSyntax inv when model.GetSymbolInfo(inv).Symbol is IMethodSymbol net && !Mine(net)
                && (Bridge.TryGetValue($"{net.ContainingType.Name}.{net.Name}/{net.Parameters.Length}", out var template) || Bridge.TryGetValue($"{net.ContainingType.Name}.{net.Name}", out template)):
                // Blood's generic library functions cannot infer a type from bare literals, so constants carry a suffix (100i32).
                var bridged = inv.ArgumentList.Arguments.Select(a => Expr(a.Expression) + (model.GetConstantValue(a.Expression) is { HasValue: true, Value: not (string or bool or char or null) }
                    ? Ty(model.GetTypeInfo(a.Expression).ConvertedType, a) : "")).ToList();
                if (!net.IsStatic) bridged.Insert(0, Atom(Expr(((MemberAccessExpressionSyntax)inv.Expression).Expression)));
                return string.Format(template.Contains("{T}") ? template.Replace("{T}", Ty(net.ReturnType, inv)) : template, bridged.ToArray());
            case InvocationExpressionSyntax inv:
                if (model.GetSymbolInfo(inv).Symbol is not IMethodSymbol callee || !Mine(callee))
                    throw new Unsupported(inv, $"'{inv.Expression}': it is not in this file and not in the bridge table");
                var toBase = inv.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax }; // base.Method(): that class's own code
                var recv = callee.IsStatic ? "" : inv.Expression is MemberAccessExpressionSyntax target && !toBase ? Atom(Expr(target.Expression)) : "this";
                var fn = callee.IsStatic ? Id(callee.Name + Gen(callee)) : IsDispatched(callee) && !toBase ? Dispatcher(callee) + Gen(callee) : Fn(callee, callee.Name + Gen(callee));
                if (!callee.IsStatic && IsShared(callee.ContainingType))
                {
                    if (structThis && recv == "this") throw new Unsupported(inv, "calling a method of the object from its own constructor, in a class whose objects are shared (do it after `new`)");
                    return Call($"{TypeName(callee.ContainingType)}.{fn}", callee, inv.ArgumentList, Fails(callee) ? "?" : "", recv);
                }
                if (Writes(callee) && recv.Contains("sangre_heap"))
                    throw new Unsupported(inv, $"calling {callee.Name} on an object that is kept inside a shared object, while {callee.Name} itself works with shared objects");
                // a method that takes the heap has it as its first parameter, so the object cannot stand before the dot
                if (!callee.IsStatic && TakesHeap(callee))
                    return Call($"{(family.TryGetValue(callee.ContainingType, out var joined) ? joined : TypeName(callee.ContainingType))}.{fn}", callee, inv.ArgumentList, Fails(callee) ? "?" : "", (mutThis.Contains(callee) ? "mut " : "") + recv);
                return Call($"{(callee.IsStatic ? "" : recv + ".")}{fn}", callee, inv.ArgumentList, Fails(callee) ? "?" : "");
            default:
                throw new Unsupported(e, $"'{e.Kind()}'");
        }
    }

    // Arguments of a call to a method in this file: `mut` where the method changes what it is given.
    // A computed property read: a call on the object, or on its heap index.
    string Member(string recv, ITypeSymbol? type, ISymbol prop, SyntaxNode at)
    {
        if (IsShared(type))
            return structThis && recv == "this" ? throw new Unsupported(at, "reading a computed property of the object in its own constructor, in a class whose objects are shared")
                : $"{TypeName(Bare(type!))}.{Fn(prop)}({Heap(prop, true)}{recv})";
        if (Writes(prop) && recv.Contains("sangre_heap")) throw new Unsupported(at, $"reading {prop.Name} of an object that is kept inside a shared object, while {prop.Name} itself works with shared objects");
        return $"{recv}.{Fn(prop)}({Heap(prop, false)})";
    }

    // A new object: the value itself, or for a shared class its place in the heap.
    string Made(ITypeSymbol type, string value) => !IsShared(type) ? value
        : collects ? $"{{ let sangre_made: {TypeName(type)} = {value}; sangre_new_{TypeName(type)}(mut sangre_heap, sangre_made) }}"
        : $"{{ let sangre_made: {TypeName(type)} = {value}; sangre_heap.{TypeName(type)}.push(sangre_made); sangre_heap.{TypeName(type)}.len() - 1 }}";

    // ---- Freeing shared objects: mark and sweep.
    // At a safe point (the end of a loop body in Main; after each message of a window) every variable that can hold a
    // shared object is known. From those, everything reachable is marked; the rest is blanked and its slot is used
    // again by the next `new`. It runs when as many objects were made since the last time as were alive then.
    // ponytail: no safe points inside other methods, so one long loop outside Main frees nothing until it returns.
    bool collects;
    int reaches;

    // Blood that puts every shared object `e` holds on the to-do lists. "" when it can hold none; null when this
    // cannot tell (then nothing is collected there).
    string? Reach(string e, ITypeSymbol t, bool opt, string heap, string pad, HashSet<ISymbol> open, SyntaxNode at)
    {
        if (opt || IsNullableType(t))
        {
            var r = $"sangre_r{reaches++}";
            var inner = Reach(r, Bare(t), false, heap, pad + "    ", open, at);
            return inner is null or "" ? inner : $"{pad}match {e} {{ .Some({r}) => {{\n{inner}{pad}}}, .None => {{}} }}\n";
        }
        if (IsShared(t)) return $"{pad}{heap}.sangre_todo_{TypeName(t)}.push({e})\n";
        if (t is INamedTypeSymbol { IsTupleType: true } tuple)
        {
            var all = "";
            for (var i = 0; i < tuple.TupleElements.Length; i++)
            {
                if (Reach($"{e}.{i}", tuple.TupleElements[i].Type, false, heap, pad, open, at) is not { } one) return null;
                all += one;
            }
            return all;
        }
        if (IsSeq(t) || IsDict(t))
        {
            var elem = t is IArrayTypeSymbol arr ? arr.ElementType : ((INamedTypeSymbol)t).TypeArguments[^1];
            var keys = IsDict(t) ? ReachItems(e, ".keys()", ((INamedTypeSymbol)t).TypeArguments[0], heap, pad, open, at) : "";
            if (IsSet(t)) return keys;
            return keys == null || ReachItems(e, IsDict(t) ? ".values()" : "", elem, heap, pad, open, at) is not { } values ? null : keys + values;
        }
        if (t is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } mine && Mine(mine))
        {
            if (!open.Add(mine)) return null; // a plain object that holds its own kind through a list
            var all = "";
            foreach (var (name, type) in Fields(mine))
            {
                if (Reach($"{e}.{Id(name)}", type, false, heap, pad, open, at) is not { } one) return null;
                all += one;
            }
            open.Remove(mine);
            return all;
        }
        // anything else that could keep an object (a Func, a tuple, a HashSet of objects) is not followed
        if (InvokeOf(t) is { } invoke)
        {
            // what the lambdas of this shape captured
            var shape = FnSig(invoke, at);
            if (!FnShared(shape, [])) return "";
            if (!fnOpen.Add(shape)) return null; // a lambda that holds a lambda of its own shape: not followed
            var all = "";
            foreach (var f in fnValues.Where(f => f.Sig == shape))
            {
                if (f.This) all += $"{pad}{heap}.sangre_todo_{TypeName(f.Owner!)}.push({e}.l{f.Id}_this)\n";
                foreach (var cap in f.Captures)
                {
                    var one = cells.TryGetValue(cap, out var cell) ? $"{pad}{heap}.sangre_todo_{cell}.push({e}.l{f.Id}_{cap.Name})\n" : Boxed(cap) ? ReachItems($"{e}.l{f.Id}_{cap.Name}", "", CapType(cap), heap, pad, open, at)
                        : Reach($"{e}.l{f.Id}_{cap.Name}", IsOptSym(cap) ? CapType(cap) : Bare(CapType(cap)), IsOptSym(cap), heap, pad, open, at);
                    if (one == null) { fnOpen.Remove(shape); return null; }
                    all += one;
                }
            }
            fnOpen.Remove(shape);
            return all;
        }
        if (t is INamedTypeSymbol { IsGenericType: true } g && g.TypeArguments.Any(a => Reach("x", a, false, heap, pad, open, at) != "")) return null;
        return "";
    }

    string? ReachItems(string e, string take, ITypeSymbol elem, string heap, string pad, HashSet<ISymbol> open, SyntaxNode at)
    {
        var n = reaches++;
        var inner = Reach($"sangre_s{n}[sangre_i{n}]", elem, false, heap, pad + "    ", open, at);
        if (inner is null or "") return inner;
        // a copy of the list: the heap is changed while it is walked
        return $"{pad}let sangre_s{n}: Vec<{TyDecl(elem, at)}> = {e}{take}\n{pad}let sangre_i{n}: u64 = 0\n{pad}while sangre_i{n} < sangre_s{n}.len() {{\n{inner}{pad}    sangre_i{n} += 1\n{pad}}}\n";
    }

    // The data of a class; for classes joined by a base class or an interface, of all of them (they are one struct).
    IEnumerable<(string Name, ITypeSymbol Type)> Fields(INamedTypeSymbol t) =>
        (family.TryGetValue(t, out var fam) ? familyTypes.Where(x => family[x] == fam) : [t])
        .SelectMany(x => Data(x).Select(d => (d.Name, d.Type))).DistinctBy(d => d.Name);

    string Sweep(SyntaxNode at)
    {
        collects = false;
        var types = model.Nodes.OfType<TypeDeclarationSyntax>().Select(d => model.GetDeclaredSymbol(d)).OfType<INamedTypeSymbol>()
            .Where(x => !x.IsGenericType).Concat(instances).Where(x => IsShared(x)).GroupBy(x => TypeName(x)).ToDictionary(g => g.Key, g => g.First());
        if (SharedNames.Any(n => !types.ContainsKey(n) && !cellKinds.ContainsKey(n))) return "";
        var names = SharedNames.Order().ToList();
        var b = new StringBuilder();
        foreach (var n in names)
        {
            b.AppendLine().AppendLine($"priv fn sangre_new_{n}(mut sangre_heap: SangreHeap, move made: {n}) -> u64 {{");
            b.AppendLine("    sangre_heap.sangre_made += 1");
            b.AppendLine("    sangre_heap.sangre_seq += 1");
            b.AppendLine("    sangre_heap.sangre_all += 1");
            b.AppendLine($"    if sangre_heap.sangre_nfree_{n} > 0 {{");
            b.AppendLine($"        sangre_heap.sangre_nfree_{n} -= 1");
            b.AppendLine($"        let at: u64 = sangre_heap.sangre_free_{n}[sangre_heap.sangre_nfree_{n}]");
            b.AppendLine($"        sangre_heap.{n}[at] = move made");
            b.AppendLine($"        sangre_heap.sangre_born_{n}[at] = sangre_heap.sangre_seq");
            b.AppendLine("        return at");
            b.AppendLine("    }");
            b.AppendLine($"    sangre_heap.{n}.push(move made)");
            b.AppendLine($"    sangre_heap.sangre_born_{n}.push(sangre_heap.sangre_seq)");
            b.AppendLine($"    return sangre_heap.{n}.len() - 1");
            b.AppendLine("}");
        }
        // `mark`: objects made before the running method began are kept and followed, whatever reaches them. The
        // methods that called it may still hold them, and only the running method's variables are known here.
        b.AppendLine().AppendLine("priv fn sangre_sweep(mut sangre_heap: SangreHeap, mark: u64) {");
        foreach (var n in names)
        {
            b.AppendLine($"    sangre_heap.sangre_live_{n}.clear()");
            b.AppendLine($"    while sangre_heap.sangre_live_{n}.len() < sangre_heap.{n}.len() {{ sangre_heap.sangre_live_{n}.push(false) }}");
            b.AppendLine($"    let k_{n}: u64 = 0");
            b.AppendLine($"    let o_{n}: u64 = 1");
            b.AppendLine($"    while mark > 0 && o_{n} < sangre_heap.{n}.len() {{");
            b.AppendLine($"        if sangre_heap.sangre_born_{n}[o_{n}] <= mark {{ sangre_heap.sangre_todo_{n}.push(o_{n}) }}");
            b.AppendLine($"        o_{n} += 1");
            b.AppendLine("    }");
        }
        b.AppendLine("    let again: bool = true");
        b.AppendLine("    while again {");
        b.AppendLine("        again = false");
        foreach (var n in names)
        {
            var open = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            var inside = "";
            foreach (var (name, type) in cellKinds.TryGetValue(n, out var kind) ? [("v", CellOpt(kind) ? CapType(kind) : Bare(CapType(kind)))] : Fields(types[n]))
            {
                if (Reach($"sangre_heap.{n}[at].{Id(name)}", type, kind != null && CellOpt(kind), "sangre_heap", "                ", open, at) is not { } one) return "";
                inside += one;
            }
            b.AppendLine($"        while k_{n} < sangre_heap.sangre_todo_{n}.len() {{");
            b.AppendLine("            again = true");
            b.AppendLine($"            let at: u64 = sangre_heap.sangre_todo_{n}[k_{n}]");
            b.AppendLine($"            k_{n} += 1");
            b.AppendLine($"            if !sangre_heap.sangre_live_{n}[at] {{");
            b.AppendLine($"                sangre_heap.sangre_live_{n}[at] = true");
            b.Append(inside);
            b.AppendLine("            }");
            b.AppendLine("        }");
        }
        b.AppendLine("    }");
        b.AppendLine("    let live: u64 = 0");
        foreach (var n in names)
        {
            b.AppendLine($"    sangre_heap.sangre_todo_{n}.clear()");
            b.AppendLine($"    sangre_heap.sangre_free_{n}.clear()");
            b.AppendLine($"    let i_{n}: u64 = 1"); // slot 0 is the blank object
            b.AppendLine($"    while i_{n} < sangre_heap.{n}.len() {{");
            b.AppendLine($"        if sangre_heap.sangre_live_{n}[i_{n}] {{ live += 1 }} else {{ sangre_heap.{n}[i_{n}] = {n} {{}}; sangre_heap.sangre_born_{n}[i_{n}] = 18446744073709551615u64; sangre_heap.sangre_free_{n}.push(i_{n}) }}");
            b.AppendLine($"        i_{n} += 1");
            b.AppendLine("    }");
            b.AppendLine($"    sangre_heap.sangre_nfree_{n} = sangre_heap.sangre_free_{n}.len()");
        }
        b.AppendLine("    sangre_heap.sangre_made = 0");
        b.AppendLine("    sangre_heap.sangre_limit = if live > 1000 { live } else { 1000 }");
        // A sweep inside a method keeps everything older than the method, so it must not put off the full sweep
        // (at the end of a round of Main's loops, after a message), which counts on its own.
        b.AppendLine("    if mark == 0 { sangre_heap.sangre_all = 0; sangre_heap.sangre_all_limit = sangre_heap.sangre_limit }");
        b.AppendLine("}");
        collects = true;
        return b.ToString();
    }

    // The safe point at the end of a loop body, in any method that may change the heap.
    IMethodSymbol? running;                              // the method being written
    readonly List<(string Name, ITypeSymbol Elem)?> walked = []; // lists the foreach loops around this point walk; null: unknown
    bool CanSweep => collects && running != null && !structThis && (HeapLocal(running) || Writes(running));
    bool HeapLocal(IMethodSymbol m) => m.Name == "Main" && m.IsStatic && !IsUi || Exported(m) && Heapy(m);
    void Collect(StatementSyntax loop, StatementSyntax body)
    {
        if (!CanSweep) return;
        if (loop.Ancestors().Any(a => a is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)) return;
        if ((body is BlockSyntax block ? block.Statements.LastOrDefault() : body) is ReturnStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax or ThrowStatementSyntax) return;
        var pos = body.Span.End - 1;
        var open = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var pad = new string(' ', (depth + 2) * 4);
        var roots = "";
        if (!running!.IsStatic)
        {
            if (Reach("this", Bare(running.ContainingType), false, "sangre_heap", pad, open, loop) is not { } self) return;
            roots += self;
        }
        foreach (var held in walked)
        {
            if (held is not { } list || ReachItems(list.Name, "", list.Elem, "sangre_heap", pad, open, loop) is not { } items) return;
            roots += items;
        }
        foreach (var local in model.SemanticFor(loop).LookupSymbols(pos).Where(x => x is ILocalSymbol or IParameterSymbol))
        {
            var decl = local.DeclaringSyntaxReferences[0].GetSyntax();
            if (decl.SpanStart >= pos) continue;
            if (decl.Ancestors().OfType<SwitchSectionSyntax>().FirstOrDefault() is { } section && !section.Span.Contains(pos)) continue;
            var type = local is ILocalSymbol l ? l.Type : ((IParameterSymbol)local).Type;
            if (cells.TryGetValue(local, out var cell))
            {
                if (local is ILocalSymbol && aliases.ContainsKey(local)) roots += $"{pad}sangre_heap.sangre_todo_{cell}.push({Id(local.Name)}_cell)\n";
                continue;
            }
            var aliased = aliases.TryGetValue(local, out var place);
            if (aliased && !IsShared(type)) continue; // a second name for something that is reached anyway
            // `var x = new T()` is typed T? by C#; whether the local is an Option is IsOptSym's call
            if (Reach(aliased ? place! : Id(local.Name), IsOptSym(local) ? type : Bare(type), !aliased && IsOptSym(local), "sangre_heap", pad, open, loop) is not { } one) return;
            roots += one;
        }
        depth++;
        Line(HeapLocal(running) ? "if sangre_heap.sangre_all >= sangre_heap.sangre_all_limit {" : "if sangre_heap.sangre_made >= sangre_heap.sangre_limit {");
        Blood.Append(roots);
        Line("    sangre_sweep(mut sangre_heap, sangre_mark)");
        Line("}");
        depth--;
    }

    string Args(IMethodSymbol callee, ArgumentListSyntax list) => string.Join(", ", list.Arguments.Select((a, i) =>
        Mut(callee.Parameters[i]) ? $"mut {Place(a.Expression)}" : IsOptSym(callee.Parameters[i]) ? Stored(a.Expression, true) : Expr(a.Expression)));

    // A whole call. C# lets one argument be changed while another reads from the same variable, as in
    // Load(s.Nodes, n, s.Nodes[n].Path); Blood does not, so those reads are taken into locals first.
    int hoists;
    string Call(string head, IMethodSymbol callee, ArgumentListSyntax list, string tail, string? handle = null)
    {
        ISymbol? Base(ExpressionSyntax x) => x switch
        {
            MemberAccessExpressionSyntax m => Base(m.Expression),
            ElementAccessExpressionSyntax el => Base(el.Expression),
            ParenthesizedExpressionSyntax par => Base(par.Expression),
            IdentifierNameSyntax name => model.GetSymbolInfo(name).Symbol,
            _ => null,
        };
        var changed = list.Arguments.Where((a, i) => Mut(callee.Parameters[i])).Select(a => Base(a.Expression)).Where(b => b != null).ToList();
        var lets = new List<string>();
        var args = list.Arguments.Select((a, i) =>
        {
            if (Mut(callee.Parameters[i]))
                return Place(a.Expression) is var spot && TakesHeap(callee) && spot.Contains("sangre_heap")
                    ? throw new Unsupported(a, $"handing '{a}' to {callee.Name}, which changes it: it is kept inside a shared object, and {callee.Name} works with shared objects too")
                    : $"mut {spot}";
            if (Writes(callee) && !model.GetConstantValue(a.Expression).HasValue && (IsOptSym(callee.Parameters[i]) ? Stored(a.Expression, true) : Owned(a.Expression)) is var read && read.Contains("sangre_heap"))
            {
                // the callee gets the whole heap, so what an argument reads from it is read first
                lets.Add($"let sangre_arg{hoists}: {TyDecl(callee.Parameters[i].Type, a)} = {read}; ");
                return $"sangre_arg{hoists++}";
            }
            if (IsOptSym(callee.Parameters[i])) return Stored(a.Expression, true);
            var reads = a.Expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(n => changed.Any(c => SymbolEqualityComparer.Default.Equals(c, model.GetSymbolInfo(n).Symbol)));
            if (!reads || model.GetConstantValue(a.Expression).HasValue) return Expr(a.Expression);
            var name = $"sangre_arg{hoists++}";
            lets.Add($"let {name} = {Owned(a.Expression)}; ");
            return name;
        }).ToList();
        if (handle != null) args.Insert(0, handle);
        if (TakesHeap(callee)) args.Insert(0, Heap(callee, false));
        var call = $"{head}({string.Join(", ", args)}){tail}";
        return lets.Count == 0 ? call : $"{{ {string.Concat(lets)}{call} }}";
    }

    string List(IEnumerable<ExpressionSyntax> items) => $"[{string.Join(", ", items.Select(Owned))}]";
}

// How the program's own files are parsed: the same way each time one is parsed again after a rewrite.
static class Parse { public static CSharpParseOptions Options = CSharpParseOptions.Default; }
