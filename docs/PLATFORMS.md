# Which platforms can Sangre reach?

Tried on 31 December 2026 from one Mac Studio (Apple silicon), Blood 0.0.25. "Built" means Blood produced the file
here; "ran" means the file was started on that system. Only what is marked "ran" has been seen working.

| Platform | Result | What was built |
|---|---|---|
| macOS, Apple silicon | Built and ran | Everything: console programs, servers, windows, libraries |
| macOS, Intel | Built | Hello, 203,248 bytes. Not run: no Intel Mac here |
| Linux x64 | Built and ran (Ubuntu 24.04) | Hello, 178,408 bytes; the sync server and its demo. `sangre build --target linux-x64` |
| Android, ARM 64 | Built | Hello as a command-line program, 183,656 bytes. Not run on a device; not an app with a screen |
| WebAssembly, browser | Built and ran | The maze library, 2,809 bytes. `sangre build --wasm` |
| WebAssembly, WASI | Built | Hello, 77,424 bytes. Not run: no WASI runtime here |
| iOS, iOS simulator, tvOS, visionOS, watchOS, Mac Catalyst | Built | The maze library as a static library, about 495,000 bytes each. An app must be made around it in Xcode |
| Linux ARM 64 | Not yet | Linking needs the C library's files from a Linux ARM machine, as x64 did |
| Windows x64, Windows ARM | Not yet | Linking needs Windows' own libraries (`kernel32.lib`...), which come with the Windows SDK |

## What this means

- Code that only computes, keeps data and talks over the network travels furthest: it built for every system
  that had its system libraries here.
- Sangre itself offers two of these today, `--target linux-x64` and `--wasm`. The others were built by asking Blood
  directly with the Blood source Sangre wrote.
- Windows on screen are a different matter. Sangre's windows are drawn by Blood's `ui` package, seen here on macOS
  only. Its guide names desktop, iOS and the web; none of those was tried here beyond macOS.
- On the Apple devices and on Android, what comes out is a library or a command-line program, not an app someone
  can install. The app around it is still to be made.
