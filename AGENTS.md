# Instructions for an agent

Sangre turns C# into a native program through [Blood](https://github.com/anomalyco/blood). This file tells a
coding agent how to install it on a machine and use it. People can follow it too.

## 1. What the machine needs

A Mac with Apple silicon. Check each one first; install only what is missing.

| Needed | Check | Install |
|---|---|---|
| Xcode Command Line Tools | `xcode-select -p` | `xcode-select --install` (opens a dialog: the person confirms it) |
| .NET 10 SDK | `dotnet --version` | `brew install dotnet` or https://dotnet.microsoft.com/download |
| Blood | `~/.blood/bin/blood -V` | See below |
| lldb (only for `sangre debug`) | `lldb --version` | Comes with the Command Line Tools |

Blood's installer is a script from the internet. Read
[Blood's own instructions](https://github.com/anomalyco/blood#get-started), show the person the command, and run it
only after they say yes. At the time of writing it is:

```bash
curl -fsSLO https://github.com/anomalyco/blood/raw/HEAD/tools/install/install.sh && sh install.sh
```

Sangre is tested with Blood 0.0.30 (and needs it: 0.0.25 reads a package file differently). Blood changes often; if a newer one breaks the build, say so and name both versions.

## 2. Download and install Sangre

```bash
git clone https://github.com/egarim/sangre && cd sangre
```

```bash
dotnet pack sangre -c Release -o pkg && dotnet pack templates -o pkg
```

```bash
dotnet tool uninstall -g Sangre; dotnet tool install -g Sangre --add-source pkg --no-cache
```

```bash
dotnet new install pkg/Sangre.Templates.0.3.0.nupkg
```

The tool lands in `~/.dotnet/tools`. If `sangre` is not found, add that folder to `PATH`. If it starts but cannot
find .NET (Homebrew installs), set `DOTNET_ROOT=/opt/homebrew/share/dotnet`.

Sangre is not on NuGet yet, so it is packed from the repo as above.

## 3. Check the install

```bash
sangre doctor
```

Every row must say `ok` (`wasm-ld`, Binaryen and MinGW-w64 are optional). Then, inside the repo:

```bash
./test.sh
```

It builds every sample, compares each program's output with .NET, and must end with `ALL OK`. It takes a few minutes.

## 4. Sangre Studio (optional)

```bash
./install-studio.sh
```

This puts `Sangre Studio.app` in `~/Applications`. It opens `~/SangreProjects` as its solution. Open it with
`open -a "Sangre Studio"`.

## 5. Use it

```bash
sangre new console Hello        # or: window, library
sangre check Hello              # is this C# inside what Sangre supports? builds nothing
sangre build Hello              # native program in out/hello/hello, under the folder you are in
sangre build Hello --target linux-x64   # the same program for Linux (first: tools/linux-sysroot.sh <ssh host>)
sangre build Hello --target windows-x64 # Hello.exe for Windows (first: brew install mingw-w64 llvm)
sangre build MyLibrary --wasm   # a library as WebAssembly for a web page (needs wasm-ld: brew install lld)
sangre test Hello               # runs [Test] or xUnit [Fact] methods natively
sangre debug Hello --break Hello.cs:12    # prints the variables each time that line is reached
sangre app MyWindow --name "My App"       # a macOS .app from a window program
```

A path can be one `.cs` file or a folder. Inside the repo, `./sangre.sh` is the same command run from source.

## 6. Writing C# for Sangre

- Read [docs/GUIDE.md](docs/GUIDE.md) before writing code: it lists the C# that works and what does not.
- Run `sangre check` after each change. When Sangre does not support something it stops with the file, the line
  and the reason. Rewrite that line the way the guide shows; do not work around it in the generated Blood.
- Never edit files in `out/`. They are written again on every build.
- The same file must still run under .NET (`dotnet run File.cs`). Comparing the two outputs is the test.

## 7. Changing Sangre itself

- The translator is one file, `sangre/Program.cs`; the Blood helpers are in `sangre/runtime.blood`; the C# face of
  the window controls is `sangre/Sangre.UI.cs`. The Studio is `sample/Studio.cs`, built by Sangre.
- A C# feature that is missing gets added to the translator, with a sample in `sample/` whose output is compared
  with .NET in `test.sh`, and a line in `docs/GUIDE.md`.
- `./test.sh` must end with `ALL OK` before a commit.
- Work on a branch and open a pull request. Do not push to `main`, and do not merge unless the owner asks.
- `./shot.sh studio out.png "node=3;node=11;build"` drives the Studio with a script and saves a picture, for checking
  a change to it without a person at the screen.
