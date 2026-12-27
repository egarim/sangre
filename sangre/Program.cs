// Sangre: C# for Blood. Translates a subset of C# to Blood and builds it natively.
// Usage: sangre build <file.cs> [outdir]      (outdir defaults to out/<name>)
//   file has a static Main  -> native executable  <outdir>/<name>   (a window, if Main calls Sangre.App.Run)
//   otherwise               -> native library     <outdir>/lib<name>.dylib + Native.g.cs (C# bindings)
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
if (args.Length < 2 || args[0] is not ("build" or "check"))
{
    Console.Error.WriteLine("usage: sangre build <file.cs> [outdir]   translate and build\n       sangre check <file.cs>            translate only: is this file inside what Sangre supports?\n       sangre new console|library|window <Name>   write a starter project (the same as dotnet new sangre-<kind>)\n       sangre doctor                     is everything installed?");
    return 2;
}
var pkg = new string(Path.GetFileNameWithoutExtension(args[1]).ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '_').ToArray());
var outDir = args.Length > 2 ? args[2] : Path.Combine("out", pkg);
var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(args[1]), path: args[1]);
var comp = CSharpCompilation.Create(pkg, [tree, CSharpSyntaxTree.ParseText("global using System;"),
     CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sangre.UI.cs")), path: "Sangre.UI.cs")],
    ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => MetadataReference.CreateFromFile(p)),
    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
var errors = comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
if (errors.Count > 0) { errors.ForEach(e => Console.Error.WriteLine(e)); return 1; }

Translator t;
try { t = new Translator(comp.GetSemanticModel(tree), pkg); t.Run(tree.GetCompilationUnitRoot()); }
catch (Unsupported u) { Console.Error.WriteLine(u.Message); return 1; }

if (args[0] == "check") { Console.WriteLine($"sangre: {args[1]} is ok: a {(t.IsUi ? "window" : t.IsExe ? "console program" : $"library with {t.Exports.Count} exported methods")}"); return 0; }

Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "lib.blood"), t.Blood.ToString());
File.WriteAllText(Path.Combine(outDir, "sangre_rt.blood"), $"namespace {pkg}\n\n" + File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "runtime.blood")));
const string UiDeps = "    deps: [\n        Dep { name: \"ui\", source: .Blood, allow_ffi: true, allow_callbacks: [\"blood_ui_live_relayout_cb\"] }\n        Dep { name: \"ui.app\", source: .Blood, allow_ffi: true }\n    ]\n";
File.WriteAllText(Path.Combine(outDir, "package.blood"), t.IsExe
    ? $"Package {{\n    name: \"{pkg}\"\n    entry: \"{pkg}.main\"\n{(t.IsUi ? UiDeps : "")}}}\n"
    : $"Package {{\n    name: \"{pkg}\"\n    ffi: Ffi {{ symbols: [{string.Join(", ", t.Exports.Select(e => $"\"{e}\""))}] }}\n}}\n");
if (!t.IsExe) File.WriteAllText(Path.Combine(outDir, "Native.g.cs"), t.Bindings.ToString());

int Blood(params string[] bloodArgs)
{
    var info = new ProcessStartInfo(blood) { WorkingDirectory = outDir };
    foreach (var a in bloodArgs) info.ArgumentList.Add(a);
    using var proc = Process.Start(info)!;
    proc.WaitForExit();
    return proc.ExitCode;
}
if (t.IsUi && Blood("pkg", "lock") is var locked and not 0) return locked; // fetches Blood's ui packages
var lib = OperatingSystem.IsWindows() ? $"{pkg}.dll" : OperatingSystem.IsMacOS() ? $"lib{pkg}.dylib" : $"lib{pkg}.so";
var code = t.IsExe ? Blood("build", $"{pkg}.main", "-o", pkg) : Blood("build", pkg, "--emit", "cdylib", "-o", lib);
if (code == 0) Console.WriteLine($"sangre: {args[1]} -> {Path.Combine(outDir, t.IsExe ? pkg : lib)}");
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
    Row("wasm-ld (only for WebAssembly, which Sangre does not build yet)", Ask("wasm-ld", "--version"), "not needed today", needed: false);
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

class Unsupported(SyntaxNode at, string what)
    : Exception($"{at.GetLocation().GetLineSpan().Path}({at.GetLocation().GetLineSpan().StartLinePosition.Line + 1}): sangre does not support {what} yet");

class Translator(SemanticModel model, string pkg)
{
    public readonly StringBuilder Blood = new(), Bindings = new();
    public readonly List<string> Exports = [];
    public bool IsExe, IsUi;
    IMethodSymbol? appRun; // the Sangre.App.Run<State, Msg> call, when this is a UI program
    int keys;
    readonly Stack<ForStatementSyntax?> loops = new(); // innermost loop; non-null when it is a `for`
    readonly HashSet<ISymbol> io = new(SymbolEqualityComparer.Default);        // methods that (transitively) write to the console
    readonly HashSet<ISymbol> mutParams = new(SymbolEqualityComparer.Default); // array parameters whose elements get written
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
        ["String.StartsWith"] = "{0}.starts_with({1})",
        ["String.EndsWith"] = "{0}.ends_with({1})",
        ["String.Trim"] = "{0}.trim()",
        ["String.Replace"] = "{0}.replace({1}, {2})",
        ["Math.Max"] = "std.num.max({0}, {1})",
        ["Math.Min"] = "std.num.min({0}, {1})",
        ["Math.Abs"] = "sangre_abs_{T}({0})",
    };

    static string Id(string name) => Keywords.Contains(name) ? "r#" + name : name;
    static bool Same(ITypeSymbol? a, ITypeSymbol? b) => SymbolEqualityComparer.Default.Equals(a, b);
    static bool IsString(ITypeSymbol? t) => t?.SpecialType == SpecialType.System_String;
    static ExpressionSyntax Unparen(ExpressionSyntax e) => e is ParenthesizedExpressionSyntax p ? Unparen(p.Expression) : e;

    static bool IsList(ITypeSymbol? t) => t is INamedTypeSymbol { Name: "List", TypeArguments.Length: 1, ContainingNamespace.Name: "Generic" };
    static bool IsSeq(ITypeSymbol? t) => t is IArrayTypeSymbol || IsList(t); // both are a Blood Vec
    // List<T> methods that change the list: the receiver has to be writable.
    static readonly HashSet<string> ListWrites = ["Add", "Clear", "RemoveAt", "Insert", "Remove", "Reverse", "Sort"];

    bool Mine(ISymbol? s) => s != null && s.DeclaringSyntaxReferences.Any(r => r.SyntaxTree == model.SyntaxTree);
    static bool IsView(ITypeSymbol? t) => t is { Name: "View", ContainingNamespace.Name: "Sangre" };
    bool IsAppRun(InvocationExpressionSyntax inv) => model.GetSymbolInfo(inv).Symbol is IMethodSymbol { Name: "Run", ContainingType: { Name: "App", ContainingNamespace.Name: "Sangre" } };

    string Ty(ITypeSymbol? t, SyntaxNode at) => t switch
    {
        IArrayTypeSymbol { Rank: 1 } a => $"Vec<{Ty(a.ElementType, at)}>",
        INamedTypeSymbol l when IsList(l) => $"Vec<{Ty(l.TypeArguments[0], at)}>",
        _ when IsView(t) && appRun != null => $"ui.View<{appRun.TypeArguments[1].Name}>",
        INamedTypeSymbol { TypeKind: TypeKind.Enum or TypeKind.Struct, SpecialType: SpecialType.None } n when Mine(n) => n.Name,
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

    void Line(string s) => Blood.Append(' ', depth * 4).AppendLine(s);

    bool IsConsole(InvocationExpressionSyntax inv) => model.GetSymbolInfo(inv).Symbol is IMethodSymbol
        { Name: "Write" or "WriteLine", ContainingType: { Name: "Console", ContainingNamespace.Name: "System" } };

    public void Run(CompilationUnitSyntax root)
    {
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToList();
        IsExe = methods.Any(m => m.Identifier.Text == "Main");
        appRun = root.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(IsAppRun).Select(i => (IMethodSymbol)model.GetSymbolInfo(i).Symbol!).FirstOrDefault();
        IsUi = appRun != null;
        Analyze(methods);

        Blood.AppendLine($"// Generated by sangre from {Path.GetFileName(root.SyntaxTree.FilePath)}. Do not edit.").AppendLine($"namespace {pkg}");
        Bindings.AppendLine("// Generated by sangre. Do not edit.").AppendLine("using System.Runtime.InteropServices;").AppendLine("namespace BloodNative;");
        foreach (var en in root.DescendantNodes().OfType<EnumDeclarationSyntax>())
            Blood.AppendLine().AppendLine($"@derive(Copy, Eq) pub enum {en.Identifier.Text} {{ {string.Join(", ", en.Members.Select(x => x.Identifier.Text))} }}");
        foreach (var st in root.DescendantNodes().OfType<StructDeclarationSyntax>())
        {
            var fields = model.GetDeclaredSymbol(st)!.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic).ToList();
            if (st.Members.Any(x => x is not FieldDeclarationSyntax)) throw new Unsupported(st, "struct members other than fields");
            Blood.AppendLine().AppendLine($"{(fields.Any(f => IsString(f.Type) || IsSeq(f.Type)) ? "" : "@derive(Copy) ")}pub struct {st.Identifier.Text} {{");
            foreach (var f in fields) Blood.AppendLine($"    {Id(f.Name)}: {Ty(f.Type, st)} = {Zero(f.Type, st)}");
            Blood.AppendLine("}");
        }
        var seen = new HashSet<string>();
        foreach (var cls in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            Bindings.AppendLine($"public static class {cls.Identifier.Text}").AppendLine("{")
                .AppendLine($"    const string Lib = \"{pkg}\";")
                .AppendLine("    [DllImport(Lib)] static extern int blood_last_trap_code();")
                .AppendLine("    [DllImport(Lib)] static extern IntPtr blood_last_trap_msg();")
                // A trapped Blood call (overflow, divide by zero) returns 0; turn that into an exception.
                .AppendLine("    static void Check() { var c = blood_last_trap_code(); if (c != 0) throw new InvalidOperationException($\"Blood trap {c}: {Marshal.PtrToStringUTF8(blood_last_trap_msg())}\"); }");
            foreach (var member in cls.Members)
            {
                if (member is not MethodDeclarationSyntax m) throw new Unsupported(member, "class members other than methods");
                if (!seen.Add(m.Identifier.Text)) throw new Unsupported(m, "overloads or duplicate method names");
                Method(m);
            }
            Bindings.AppendLine("}");
        }
    }

    string Zero(ITypeSymbol t, SyntaxNode at) => t switch
    {
        INamedTypeSymbol { TypeKind: TypeKind.Enum } e when Mine(e) => $"{e.Name}.{e.GetMembers().OfType<IFieldSymbol>().First().Name}",
        _ when IsSeq(t) => "[]", // ponytail: an unset list or array field is empty where C# has null
        _ => t.SpecialType switch
        {
            SpecialType.System_String => "\"\"", SpecialType.System_Boolean => "false",
            SpecialType.System_Single or SpecialType.System_Double => "0.0",
            SpecialType.None => throw new Unsupported(at, $"a default value for '{t}'"),
            _ => "0",
        },
    };

    // Which methods print, and which array parameters are written through: both spread along calls.
    void Analyze(List<MethodDeclarationSyntax> methods)
    {
        IParameterSymbol? Param(ExpressionSyntax e) => model.GetSymbolInfo(Unparen(e)).Symbol as IParameterSymbol;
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
                    ExpressionSyntax? written = node switch
                    {
                        AssignmentExpressionSyntax a => a.Left,
                        PostfixUnaryExpressionSyntax p => p.Operand,
                        PrefixUnaryExpressionSyntax p when p.OperatorToken.Text is "++" or "--" => p.Operand,
                        _ => null,
                    };
                    if (written is ElementAccessExpressionSyntax el && Param(el.Expression) is { } wp) changed |= mutParams.Add(wp);
                    if (node is not InvocationExpressionSyntax inv) continue;
                    if (IsConsole(inv)) { changed |= io.Add(self); continue; }
                    if (inv.Expression is MemberAccessExpressionSyntax lm && IsList(model.GetTypeInfo(lm.Expression).Type))
                    {
                        if (ListWrites.Contains(lm.Name.Identifier.Text) && Param(lm.Expression) is { } lp) changed |= mutParams.Add(lp);
                        continue;
                    }
                    if (model.GetSymbolInfo(inv).Symbol is not IMethodSymbol callee) continue;
                    if (io.Contains(callee)) changed |= io.Add(self);
                    for (var i = 0; i < inv.ArgumentList.Arguments.Count && i < callee.Parameters.Length; i++)
                        if (mutParams.Contains(callee.Parameters[i]) && Param(inv.ArgumentList.Arguments[i].Expression) is { } pp) changed |= mutParams.Add(pp);
                }
            }
        }
    }

    void Method(MethodDeclarationSyntax m)
    {
        var sym = model.GetDeclaredSymbol(m)!;
        if (!sym.IsStatic) throw new Unsupported(m, "instance methods");
        if (sym.IsGenericMethod) throw new Unsupported(m, "generic methods");
        foreach (var p in sym.Parameters) if (p.RefKind is not (RefKind.None or RefKind.Ref)) throw new Unsupported(m, "out/in parameters");

        var name = m.Identifier.Text;
        var isMain = name == "Main";
        var exported = !IsExe && sym.DeclaredAccessibility == Accessibility.Public;
        if (isMain && !sym.ReturnsVoid) throw new Unsupported(m, "a Main that returns a value");
        if (exported && io.Contains(sym)) throw new Unsupported(m, "console output from a library function");
        if (exported && (sym.Parameters.Any(p => p.RefKind != RefKind.None) || sym.Parameters.Select(p => p.Type).Append(sym.ReturnType).Any(x => x.SpecialType is SpecialType.None or SpecialType.System_String)))
            throw new Unsupported(m, "anything but numbers and bool in the signature of a public library function");
        if (isMain && IsUi) { UiMain(m); return; }

        Blood.AppendLine();
        Line("@overflow(wrap)"); // C# integer arithmetic wraps by default
        if (isMain)
        {
            Line("pub fn main() fails { std.sys.IoError } {");
            depth++;
            Line("provide { std.sys.Host } {");
            depth++;
            if (sym.Parameters.Length == 1) Line($"let {Id(sym.Parameters[0].Name)}: Vec<str> = std.os.args()");
        }
        else
        {
            var pars = string.Join(", ", sym.Parameters.Select(p => $"{(mutParams.Contains(p) ? "mut " : "")}{Id(p.Name)}: {Ty(p.Type, m)}"));
            var ret = sym.ReturnsVoid ? "" : $" -> {Ty(sym.ReturnType, m)}";
            var fx = io.Contains(sym) ? " needs { std.sys.Stdio } fails { std.sys.IoError }" : "";
            Line($"{(exported ? $"@export(\"{name}\") pub" : "priv")} fn {Id(name)}({pars}){ret}{fx} {{");
            depth++;
            // Blood parameters are read-only; C# ones are plain locals. Shadow the ones that get assigned.
            var flow = m.Body != null ? model.AnalyzeDataFlow(m.Body)! : model.AnalyzeDataFlow(m.ExpressionBody!.Expression)!;
            foreach (var p in sym.Parameters.Where(p => flow.WrittenInside.Contains(p) && !mutParams.Contains(p)))
            {
                if (IsSeq(p.Type)) throw new Unsupported(m, $"assigning a new array or list to parameter '{p.Name}'");
                Line($"let {Id(p.Name)}: {Ty(p.Type, m)} = {Id(p.Name)}{(IsString(p.Type) || p.Type.TypeKind == TypeKind.Struct && p.Type.SpecialType == SpecialType.None ? ".clone()" : "")}");
            }
        }
        if (m.Body != null) foreach (var s in m.Body.Statements) Stmt(s);
        else Line(sym.ReturnsVoid ? Effect(m.ExpressionBody!.Expression) : $"return {Owned(m.ExpressionBody!.Expression)}");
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

    // Main of a UI program is exactly one App.Run(title, width, height, state, draw, update).
    void UiMain(MethodDeclarationSyntax m)
    {
        var call = m.Body?.Statements is [ExpressionStatementSyntax { Expression: InvocationExpressionSyntax only }] ? only : m.ExpressionBody?.Expression as InvocationExpressionSyntax;
        if (call == null || !IsAppRun(call)) throw new Unsupported(m, "anything in Main besides a single App.Run(...) call in a UI program");
        var a = call.ArgumentList.Arguments.Select(x => x.Expression).ToList();
        string Size(ExpressionSyntax e) => model.GetConstantValue(e) is { HasValue: true, Value: int n } ? $"{n}.0" : throw new Unsupported(e, "a window size that is not a constant");
        if (a[4] is not IdentifierNameSyntax draw || a[5] is not IdentifierNameSyntax update) throw new Unsupported(call, "anything but method names for draw and update");
        string state = appRun!.TypeArguments[0].Name, msg = appRun.TypeArguments[1].Name;
        Blood.AppendLine();
        Line($"priv fn sangre_draw(s: {state}, mut v: ui.View<{msg}>) {{");
        Line("    let root = v.style(ui.Style { pad: ui.Insets.all(24.0) })");
        Line("    v.col(\"root\", ui.Box { h: .Fill, gap: 12.0, style: root }) { mut v =>");
        Line($"        {Id(draw.Identifier.Text)}(s, mut v)");
        Line("    }");
        Line("}");
        Blood.AppendLine();
        Line($"priv fn sangre_on(mut s: {state}, move msg: {msg}, mut _cmds: ui.Cmds<{msg}>) {{");
        Line($"    {Id(update.Identifier.Text)}(mut s, msg)");
        Line("}");
        Blood.AppendLine();
        Line("pub fn main() -> u8 {");
        Line("    provide { ui.WindowHost } {");
        Line($"        ui.app.run({Str(a[0])}, {Size(a[1])}, {Size(a[2])}, {Expr(a[3])}, sangre_draw, sangre_on)");
        Line("    }");
        Line("}");
    }

    // A call on a Sangre.View: one Blood ui call. ponytail: keys are per call site, so a widget
    // created inside a loop shares one key; give loops their own keyed rows when that matters.
    void ViewCall(MemberAccessExpressionSyntax ma, InvocationExpressionSyntax inv)
    {
        var v = Expr(ma.Expression);
        var a = inv.ArgumentList.Arguments.Select(x => x.Expression).ToList();
        var key = $"\"k{keys++}\"";
        var name = ma.Name.Identifier.Text;
        void Text(string style) => Line($"{v}.text({key}, {Str(a[0])}, {v}.style({style}))");
        // A value of one of the face's own enums (Kind, Tone): only the member name crosses over.
        string Member(ExpressionSyntax e) => model.GetSymbolInfo(e).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } f ? f.Name : throw new Unsupported(e, "anything but a named value here, such as Kind.Danger");
        switch (name)
        {
            case "Label": Line($"{v}.label({Str(a[0])})"); break;
            case "Title": Text("ui.Style.plain().with_font(ui.Font.sized(22.0, ui.FACE_SEMIBOLD))"); break;
            case "Hero": Text("ui.Style.plain().with_font(ui.Font.sized(56.0, ui.FACE_SEMIBOLD))"); break;
            case "Muted": Text("ui.Style { opacity: 0.6, font: ui.Font.sized(12.0, ui.FACE_REGULAR) }"); break;
            case "Badge": Line($"ui.kit.badge(mut {v}, {key}, {Str(a[0])}, .{Member(a[1])}, .Dark)"); break;
            case "Progress": Line($"ui.kit.progress_bar(mut {v}, {key}, {Atom(Expr(a[0]))}.to_f32(), {Atom(Expr(a[1]))}.to_f32(), .Dark)"); break;
            case "Divider": Line($"ui.kit.divider_h(mut {v}, {key}, .Dark)"); break;
            case "Space": Line($"{v}.space()"); break;
            case "Button": Line($"ui.kit.button(mut {v}, {key}, {Str(a[0])}, ui.kit.ButtonStyle {{ kind: .{(a.Count > 2 ? Member(a[2]) : "Primary")} }}, .Dark, {Expr(a[1])})"); break;
            case "Card":
                if (a[2] is not SimpleLambdaExpressionSyntax { Block: { } inside } card) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Card");
                Line($"ui.kit.card_titled(mut {v}, {key}, {Str(a[0])}, {Str(a[1])}, .Elevated, .Dark) {{ mut {Id(card.Parameter.Identifier.Text)} =>");
                Body(inside);
                Line("}");
                break;
            case "Switch": Line($"ui.kit.switch(mut {v}, {key}, {Str(a[0])}, {Expr(a[1])}, {Expr(a[2])}, .Dark)"); break;
            case "Row" or "Column":
                if (a[0] is not SimpleLambdaExpressionSyntax { Block: { } body } lambda) throw new Unsupported(inv, "anything but `x => { ... }` as the body of a Row or Column");
                Line($"{v}.{(name == "Row" ? "row" : "col")}({key}, ui.Box {{ gap: 8.0{(name == "Row" ? ", align: .Center" : "")} }}) {{ mut {Id(lambda.Parameter.Identifier.Text)} =>");
                Body(body);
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
        switch (s)
        {
            case BlockSyntax b:
                Line("{"); Body(b); Line("}");
                break;
            case LocalDeclarationStatementSyntax d:
                foreach (var v in d.Declaration.Variables) Local(v);
                break;
            case ExpressionStatementSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax ma } inv } when IsView(model.GetTypeInfo(ma.Expression).Type):
                ViewCall(ma, inv);
                break;
            case ExpressionStatementSyntax e:
                Line(Effect(e.Expression));
                break;
            case SwitchStatementSyntax sw: // becomes an if/else chain
                if (Unparen(sw.Expression) is not (IdentifierNameSyntax or MemberAccessExpressionSyntax)) throw new Unsupported(sw, "switch on anything but a variable or a field");
                var subject = Expr(sw.Expression);
                var open = false;
                foreach (var sec in sw.Sections.Where(x => !x.Labels.Any(l => l is DefaultSwitchLabelSyntax)))
                {
                    var tests = sec.Labels.Select(l => l is CaseSwitchLabelSyntax c ? $"{subject} == {Atom(Expr(c.Value))}" : throw new Unsupported(l, "pattern cases"));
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
                Line($"while {Expr(w.Condition)} {{");
                loops.Push(null); Body(w.Statement); loops.Pop();
                Line("}");
                break;
            case ForEachStatementSyntax fe:
                if (!IsSeq(model.GetTypeInfo(fe.Expression).Type)) throw new Unsupported(fe, "foreach over anything but an array or a List");
                Line($"for {Id(fe.Identifier.Text)} in {Expr(fe.Expression)} {{");
                loops.Push(null); Body(fe.Statement); loops.Pop();
                Line("}");
                break;
            case ForStatementSyntax f:
                Line("{"); depth++; // own scope for the loop variable
                if (f.Declaration != null) foreach (var v in f.Declaration.Variables) Local(v);
                foreach (var init in f.Initializers) Line(Effect(init));
                Line($"while {(f.Condition != null ? Expr(f.Condition) : "true")} {{");
                loops.Push(f); Body(f.Statement); loops.Pop();
                depth++; foreach (var inc in f.Incrementors) Line(Effect(inc)); depth--;
                Line("}");
                depth--; Line("}");
                break;
            case ReturnStatementSyntax r:
                Line(r.Expression != null ? $"return {Owned(r.Expression)}" : "return");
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

    void Local(VariableDeclaratorSyntax v)
    {
        if (v.Initializer == null) throw new Unsupported(v, "locals without an initial value");
        var type = ((ILocalSymbol)model.GetDeclaredSymbol(v)!).Type;
        Line($"let {Id(v.Identifier.Text)}: {Ty(type, v)} = {Owned(v.Initializer.Value)}");
    }

    // A value that gets stored or returned. C# strings are immutable, so a copy means the same thing;
    // Blood would otherwise move the original away.
    string Owned(ExpressionSyntax e)
    {
        var s = Expr(e);
        return IsString(model.GetTypeInfo(e).Type) && Unparen(e) is IdentifierNameSyntax or ElementAccessExpressionSyntax ? $"{s}.clone()" : s;
    }

    string Place(ExpressionSyntax e) => e switch
    {
        IdentifierNameSyntax id when model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol => Id(id.Identifier.Text),
        ElementAccessExpressionSyntax => Core(e),
        MemberAccessExpressionSyntax when model.GetSymbolInfo(e).Symbol is IFieldSymbol { IsStatic: false } => Core(e),
        _ => throw new Unsupported(e, $"assigning to '{e}'"),
    };

    // An expression used for its side effect: assignment, ++/--, or a call.
    string Effect(ExpressionSyntax e)
    {
        switch (e)
        {
            case AssignmentExpressionSyntax a:
                var op = a.OperatorToken.Text;
                if (op is ">>>=" or "??=") throw new Unsupported(a, $"'{op}'");
                var tt = model.GetTypeInfo(a.Left).Type;
                if (op == "=") return $"{Place(a.Left)} = {Owned(a.Right)}";
                if (IsString(tt)) return op == "+=" ? $"{Place(a.Left)}.push({Str(a.Right)})" : throw new Unsupported(a, $"'{op}' on strings");
                var right = Expr(a.Right);
                // C# narrows the result of a compound assignment back to the target type; Blood needs both sides equal.
                if (!model.GetConstantValue(a.Right).HasValue && !Same(tt, model.GetTypeInfo(a.Right).ConvertedType))
                    right = $"({right}).to_{Ty(tt, a)}()";
                return $"{Place(a.Left)} {op} {right}";
            case PostfixUnaryExpressionSyntax p when p.OperatorToken.Text is "++" or "--":
                return $"{Place(p.Operand)} {p.OperatorToken.Text[0]}= 1";
            case PrefixUnaryExpressionSyntax p when p.OperatorToken.Text is "++" or "--":
                return $"{Place(p.Operand)} {p.OperatorToken.Text[0]}= 1";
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
        if (model.GetSymbolInfo(Unparen(e)).Symbol is IFieldSymbol { ContainingType.TypeKind: TypeKind.Enum } member) return $"{member.ContainingType.Name}.{member.Name}";
        var constant = model.GetConstantValue(e);
        if (constant is { HasValue: true, Value: not null }) return Constant(constant.Value, info.ConvertedType ?? info.Type!, e);
        var s = Core(e);
        // C# converts implicitly (int -> long, int -> double ...); Blood wants it spelled out.
        if (info.Type != null && info.ConvertedType != null && !Same(info.Type, info.ConvertedType) && !IsSeq(info.Type))
            s = $"{Atom(s)}.to_{Ty(info.ConvertedType, e)}()";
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
        var s = value switch
        {
            bool b => b ? "true" : "false",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => throw new Unsupported(at, $"constant '{value}'"),
        };
        // ponytail: NaN, infinity and exponent notation are not handled.
        if (type.SpecialType is SpecialType.System_Single or SpecialType.System_Double && !s.Contains('.')) s += ".0";
        return s;
    }

    // The inside of a Blood string literal that renders `e` the way C# would print it.
    string Parts(ExpressionSyntax e)
    {
        e = Unparen(e);
        var constant = model.GetConstantValue(e);
        if (constant is { HasValue: true, Value: not null })
            return Escape(constant.Value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : constant.Value.ToString()!);
        var type = model.GetTypeInfo(e).Type;
        if (e is InterpolatedStringExpressionSyntax interp)
            return string.Concat(interp.Contents.Select(c => c switch
            {
                InterpolatedStringTextSyntax text => Escape(text.TextToken.ValueText),
                InterpolationSyntax { AlignmentClause: null, FormatClause: null } hole => Parts(hole.Expression),
                _ => throw new Unsupported(c, "format or alignment in string interpolation"),
            }));
        if (e is BinaryExpressionSyntax { OperatorToken.Text: "+" } cat && IsString(type)) return Parts(cat.Left) + Parts(cat.Right);
        var value = Core(e); // no implicit conversion: C# boxes the value here, Blood formats it directly
        return type?.SpecialType switch
        {
            SpecialType.System_Boolean => $"${{if {value} {{ \"True\" }} else {{ \"False\" }}}}",
            SpecialType.System_Single or SpecialType.System_Double => Num(value),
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
        switch (e)
        {
            case ParenthesizedExpressionSyntax p:
                return Expr(p.Expression);
            case IdentifierNameSyntax id when model.GetSymbolInfo(id).Symbol is ILocalSymbol or IParameterSymbol:
                return Id(id.Identifier.Text);
            case InterpolatedStringExpressionSyntax:
            case BinaryExpressionSyntax { OperatorToken.Text: "+" } when IsString(model.GetTypeInfo(e).Type):
                return $"\"{Parts(e)}\"";
            case BinaryExpressionSyntax b:
                var op = b.OperatorToken.Text;
                if (op is not ("+" or "-" or "*" or "/" or "%" or "==" or "!=" or "<" or "<=" or ">" or ">=" or "&&" or "||" or "&" or "|" or "^" or "<<" or ">>"))
                    throw new Unsupported(b, $"operator '{op}'");
                var right = Atom(Expr(b.Right));
                // Blood wants the shift count in the type of the value being shifted.
                if (op is "<<" or ">>" && !model.GetConstantValue(b.Right).HasValue)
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
            case MemberAccessExpressionSyntax field when model.GetSymbolInfo(field).Symbol is IFieldSymbol { IsStatic: false } fs && Mine(fs):
                return $"{Atom(Expr(field.Expression))}.{Id(fs.Name)}";
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 } } oc when model.GetTypeInfo(oc).Type is { TypeKind: TypeKind.Struct } made && Mine(made):
                var sets = (oc.Initializer?.Expressions ?? default).Select(x => x is AssignmentExpressionSyntax { Left: IdentifierNameSyntax f } set
                    ? $"{Id(f.Identifier.Text)}: {Owned(set.Right)}" : throw new Unsupported(x, "this initializer"));
                var inside = string.Join(", ", sets);
                return made.Name + (inside == "" ? " {}" : $" {{ {inside} }}");
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Length" } len
                when model.GetTypeInfo(len.Expression).Type is IArrayTypeSymbol or { SpecialType: SpecialType.System_String }:
                // ponytail: for strings this counts UTF-8 bytes, C# counts UTF-16 units; same for ASCII.
                return $"{Atom(Expr(len.Expression))}.len().to_i32()";
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Count" } cnt when IsList(model.GetTypeInfo(cnt.Expression).Type):
                return $"{Atom(Expr(cnt.Expression))}.len().to_i32()";
            case BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 } } lc when IsList(model.GetTypeInfo(lc).Type):
                return lc.Initializer != null ? List(lc.Initializer.Expressions) : $"Vec.new<{Ty(((INamedTypeSymbol)model.GetTypeInfo(lc).Type!).TypeArguments[0], lc)}>()";
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax lm } li when IsList(model.GetTypeInfo(lm.Expression).Type):
                var list = Atom(Expr(lm.Expression));
                var la = li.ArgumentList.Arguments.Select(x => x.Expression).ToList();
                return lm.Name.Identifier.Text switch
                {
                    "Add" => $"{list}.push({Owned(la[0])})",
                    "Clear" => $"{list}.clear()",
                    "Reverse" when la.Count == 0 => $"{list}.reverse()",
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
                && Bridge.TryGetValue($"{net.ContainingType.Name}.{net.Name}", out var template):
                // Blood's generic library functions cannot infer a type from bare literals, so constants carry a suffix (100i32).
                var bridged = inv.ArgumentList.Arguments.Select(a => Expr(a.Expression) + (model.GetConstantValue(a.Expression) is { HasValue: true, Value: not (string or bool or null) }
                    ? Ty(model.GetTypeInfo(a.Expression).ConvertedType, a) : "")).ToList();
                if (!net.IsStatic) bridged.Insert(0, Atom(Expr(((MemberAccessExpressionSyntax)inv.Expression).Expression)));
                return string.Format(template.Replace("{T}", Ty(net.ReturnType, inv)), bridged.ToArray());
            case InvocationExpressionSyntax inv:
                if (model.GetSymbolInfo(inv).Symbol is not IMethodSymbol { IsStatic: true } callee || !Mine(callee))
                    throw new Unsupported(inv, $"'{inv.Expression}': it is not in this file and not in the bridge table");
                var callArgs = inv.ArgumentList.Arguments.Select((a, i) =>
                {
                    if (!mutParams.Contains(callee.Parameters[i])) return Expr(a.Expression);
                    return Unparen(a.Expression) is IdentifierNameSyntax ? $"mut {Expr(a.Expression)}"
                        : throw new Unsupported(a, "passing anything but a variable to a method that writes into the array");
                });
                return $"{Id(callee.Name)}({string.Join(", ", callArgs)}){(io.Contains(callee) ? "?" : "")}";
            default:
                throw new Unsupported(e, $"'{e.Kind()}'");
        }
    }

    string List(IEnumerable<ExpressionSyntax> items) => $"[{string.Join(", ", items.Select(Owned))}]";
}
