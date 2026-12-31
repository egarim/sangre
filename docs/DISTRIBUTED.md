# Sangre for distributed apps: the goals

The direction: C# in, and out comes a Blood program that keeps its own objects, runs on several machines and keeps
them in step. Each goal below ends in something that can be shown, and says what there is for an article or a film.
The sync model is the one of [SyncFramework](https://github.com/egarim/SyncFramework): every change is a delta, a
node pushes its deltas and pulls the others'.

| # | Goal | The moment to show | State |
|---|---|---|---|
| 1 | **Objects that save themselves.** `class Customer : Persistent`, a `Session`, criteria as text. | Twenty lines of C# with no SQL and no mapping; the same file under .NET and native, same output. | Done: [sample/objects](../sample/objects) |
| 2 | **Every save is a delta.** The store keeps a log of changes with who made them. | Save in one program, read the log: one line for each change. | Done: `Deltas.cs` in [sample/sync](../sample/sync) |
| 3 | **Two programs, one truth.** Two nodes push and pull deltas through a hub and end up equal. | Two terminals side by side; save in one, sync, it appears in the other; a node that was away catches up at its next sync. | Done: `sample/sync/demo.sh` |
| 4 | **The same server on Linux.** `sangre build --target linux-x64`. | The file built on the Mac running on a Linux box; then a Mac node and a Linux node in step. | Done: `tools/linux-sysroot.sh`, guide "A program for Linux" |
| 5 | **Many nodes behind one address.** A balancer in front, nodes that sync. | Requests keep being answered while a node is stopped on camera. | Done: `sample/sync/balance.sh` |
| 6 | **Talk to the SyncFramework server that exists.** The same wire format as `BIT.Data.Sync`. | A .NET app and a Sangre program syncing through one server. | Done for the wire: `sample/sync/syncframework.sh`. What is inside a delta is each node's own |
| 7 | **The same pixels everywhere.** One window rendered on two systems, the pictures compared. | Two screenshots and the count of pixels that differ. | Measured on Mac, Windows and Linux: 10% to 21% differ, and why. Not the same pixels yet |
| 8 | **CushtyUI's contract over Blood's windows.** The way [CushtyUI](https://github.com/Geevo/CushtyUI) writes a screen (`Render()`, nested `using` blocks, `.Pad(24).Gap(12)`, `[Command]` methods), implemented for Blood. | One app's source: run by CushtyUI on Windows and Linux, and through Sangre natively on the Mac. | Needs `using` scopes, partial classes and generated commands in the translator; size to be judged |
| 9 | **Singular Framework's data API from one program.** The contract of [Singular Framework](https://github.com/egarim/singular-framework)'s app API, served by a Sangre program with its documents inside it: no .NET, no PostgreSQL. | One file started with nothing installed; `curl` saves a job, a late write gets 409 with `currentRevision`, a filtered list comes back. | Core done: [sample/singular](../sample/singular) (health, whoami, list, get, put, delete, service key, revisions), and Singular's own TypeScript client reads and writes through it. Not yet: JSON Schema and `x-rules`, people who sign in, metadata, files, the live feed |
| 10 | **Sign-in without Keycloak.** People, passwords, sessions and tokens kept in the program's own store. Keycloak is the contract: same routes, same answers, same texts. | One terminal with Keycloak and one with the Sangre program; the same 46 requests to both, and `diff` prints nothing. | Done for passwords: [sample/singular/SignIn.cs](../sample/singular/SignIn.cs) (token, refresh, logout, userinfo, keys, discovery). Not yet: the browser sign-in pages, the admin API, argon2id |
| 11 | **Places in the store.** A point in a document, and "near here" and "inside this box" as filters. PostGIS is the contract, as Singular's `near` and `bbox` use it. | A map of jobs; the same query to PostgreSQL and to the Sangre program, the same documents back in the same order. | Done for points: `near` and `box` in the store, `near=` and `bbox=` in the Singular program. Not yet: an index, lines and areas. |

The rule behind every goal: from a C# project we take the contract, the way its code is written, and implement it
on the Blood side. `Session` is XPO's contract, `Deltas` is SyncFramework's model. The same source then compiles
against the real library under .NET and against Sangre's implementation natively.

## Goal 1 in numbers

Measured on 30 December 2026, Mac Studio (Apple silicon), Blood 0.0.25.

- [sample/objects/Objects.cs](../sample/objects/Objects.cs) is 58 lines: two classes, five saves, three queries, an
  update, a delete. It has no SQL, no mapping and no JSON in it.
- Native and .NET print the same 12 lines; `test.sh` compares them.
- The native program is 2,340,932 bytes, database included, and needs only the system library. The whole run,
  with every write safely on disk, takes about 0.1 seconds (103 to 113 ms over three runs).
- How it works: .NET finds a class's fields while the program runs. Blood has nothing like that, so Sangre writes
  the session out in C# for each class as it builds (`SaveCustomer`, `QueryCustomer`...) and translates that.

## Goals 2 and 3 in numbers

Measured on 30 December 2026, same machine.

- The whole sync layer is [Deltas.cs](../sample/sync/Deltas.cs): 73 lines of C#, translated by Sangre like any
  other file. Nothing was added to the Blood runtime for it.
- `sample/sync/demo.sh` starts a hub and two nodes, saves three customers on two nodes, syncs, and prints both
  nodes' customers and one node's log. The native run and the .NET run print the same 24 lines; `test.sh` compares
  them.
- One program is hub and node: 2,556,065 bytes, database and HTTP server included.
- A change travels as the line it left in the log, for example
  `node 1 PUT /customer/101 {"Name":"Ana","Seats":12}`.

## Goal 4 in numbers

Measured on 30 December 2026. Built on the Mac Studio; run on an Ubuntu 24.04 x64 machine.

- `sangre build sample/sync --target linux-x64` gives one file of 2,922,992 bytes (the Mac's own is 2,556,065). On
  Linux it needs only the C library (`libc.so.6`): nothing to install there, no .NET, no Blood.
- Hello for Linux is 178,408 bytes.
- The hub-and-two-nodes demo prints the same 24 lines on Linux as on the Mac.
- Mixed: a hub and node 2 on Linux, node 1 on the Mac. Ana was saved on the Mac, Carla on Linux; after syncing,
  both hold both. (The Mac reached the hub through an SSH tunnel: the hub listens on its own machine only.)
- What the Mac needed once: the C library's files copied from a Linux machine (7.7 MB) and `lld`.

## Goal 10 in numbers

Measured on 31 December 2026. The reference is Keycloak 26.0 in Docker on an Ubuntu machine
(`tools/keycloak-ref.sh <ssh host>`), with the realm of `sample/singular/realm.json`: two clients and three users.
The Sangre program reads the same file. `sample/singular/signin.mjs` sends 46 requests to either one and hides
what changes from run to run (tokens, ids, times). Keycloak's output is kept in `sample/singular/signin.keycloak.txt`,
168 lines; the native program and the same C# under .NET give the same 168 lines. Every access and id token is
checked in that script, by Node, with the key the server publishes at `/certs`.

- `SignIn.cs` is 168 lines of code; with it the program is 2,110,117 bytes (it was 1,911,749).
- One sign-in took 0.09 s from the native program and 0.52 s from Keycloak, on different machines, so not a race.
- Writing against the real thing found what reading would not: a disabled account is refused before the password
  is looked at, a user with no roles has no `realm_access` at all, and a signed-out session has its own sentence.
- Singular's own client then works as a person: sign in at the program's realm, carry the token, `whoami` says who.

What is not Keycloak's, said plainly:
- **The password hash.** Keycloak's default is argon2id. Blood has no argon2, so this is PBKDF2 with SHA-256 at
  600,000 rounds, the figure Keycloak itself uses for that method (`Secret.Hash` was 100,000 before this goal).
- **The signature.** ES256, which a Keycloak realm can be set to, and the reference realm is. Keycloak's default
  is RS256; Blood cannot sign that way yet. Blood's own notes call its P-256 code early and not audited.
- **Left out of the comparison**: `aud`, `resource_access` and `allowed-origins` in the access token, which
  describe Keycloak's account console, and the refresh token's inside, which only the server reads.
- **Not built**: the browser pages (authorization code with PKCE, which phone apps use), the admin API, password
  rules, brute-force detection (off by default in Keycloak), key rotation. Two texts were not compared because
  they need a wait or a change in between: an expired refresh token and a user disabled after signing in.
- The signing key is in the store's folder as it is, as Keycloak keeps its own in its database.

## Goal 9 in numbers

Measured on 31 December 2026 on the Mac Studio. `sample/singular/Singular.cs` is 187 lines of code; the program is
1,911,749 bytes and holds the server and the document store. `sample/singular/check.sh` sends 35 requests with
`curl`; the native program and the same file under .NET give the same 100 lines. The answers were written from
Singular's `docs/guide/reference/http-api.md` and its source at version 0.110.0; they were not compared with a
running Singular server.

**Singular's own client works against it.** `sample/singular/sdk.sh` runs the TypeScript SDK (`singular-js`
0.110.0, its source unchanged, run by bun) with a service key: 24 calls through `whoami`, `upsert`, `create`,
`get`, `delete`, `expectedRevision` and the query builder (`eq`, `neq`, `gt`, `lte`, `in`, `like`, `order`,
`limit`, `offset`, `withoutCount`), and every one answers as the SDK expects, the same from the native program and
from .NET. The first run stopped at call 16: the SDK writes every filter value as JSON (`in.["omar","ana"]`,
`like."Bicycle%"`), and the program only knew the forms `curl` users write. That was the one thing to fix. The SDK
is not in this repository, so `test.sh` runs this step only when `SINGULAR_SDK` points to a checkout of it. Not
tried: the SDK's other clients (files, members, realtime, metadata), which ask for routes this program does not have.

What differs from Singular, on purpose or for now: one app, one tenant and one service key, given in the
environment; times have whole seconds; `ilike` and a `%` in the middle of a `like` are refused with 400; `neq`
and ordering follow the store's rules for missing fields and mixed types, not PostgreSQL's.

## Goal 7 in numbers

Measured on 30 December 2026. The Mac Studio drew with Metal and Core Text; a Windows 11 machine (ARM, running the
x64 program through emulation) drew with Direct3D 12 and DirectWrite. Both drew without a screen, at twice the
size, with `--headless-render`.

| Window | Size in pixels | Pixels that differ | |
|---|---|---|---|
| Counter, Mac and Windows | 880 x 720 | 119,019 of 633,600 | 18.78% |
| Counter, Mac and Linux | 880 x 720 | 130,766 of 633,600 | 20.64% |
| Counter, Windows and Linux | 880 x 720 | 62,397 of 633,600 | 9.85% |
| Gallery (`sample/Gallery.cs`), Mac and Windows | 1960 x 1520 | 478,487 of 2,979,200 | 16.06% |

Linux was added on 31 December 2026: Ubuntu 24.04 on x64, drawn with Vulkan through wgpu-native v29 and written
with FreeType and HarfBuzz in Noto Sans, the font that system gives. The program is built on the Linux machine
itself by `tools/linux-window.sh <ssh host> counter <png>` (1,269,408 bytes; it needs Blood, clang 19 and
wgpu-native there). Two builds there differ in 0 pixels. Three systems, three fonts, three pictures: the layout
agrees, the letters do not.

- **The same machine draws the same picture every time**: two runs on the Mac differ in 0 pixels, and two runs on
  Windows differ in 0 pixels. So a picture can be a test.
- **Between the two systems they are not the same.** Widths, corners, the order of things and most colours agree (the small badge is a brighter red on Windows). The
  text does not: the Mac writes with San Francisco and Windows with Segoe UI Variable, a line of Segoe is taller,
  so everything under the first line of text sits a few pixels lower. That shift is most of the 19%.
- **What it takes to reach zero**, in order: one font file that travels with the program and is used for every
  text on every system (Blood can load a font file, but only for extra faces, not for the ones its controls use);
  then the same way of turning letters into pixels, which Core Text and DirectWrite do differently even for one
  font. Neither is done.
- `tools/pixels.sh a.png b.png difference.png` counts and draws the difference; `test.sh` runs it when
  `SANGRE_WINDOWS_HOST` is set. A window program for Windows is `sangre build <program> --target windows-x64`:
  `counter.exe` is 1,500,672 bytes and `gallery.exe` 1,698,304, with nothing to install.
- Blood 0.0.25's Windows host presses Tab and Space by itself when it draws without a screen, so the first try
  showed a counter at -1. Sangre's build turns those presses off.
- Blood's Linux host presses the same keys; `tools/linux-window.sh` turns them off the same way.
- Not measured: a browser, a phone, a window shown on a real screen, and `sangre build --target linux-x64` for a
  window program (the Linux picture is built on the Linux machine, not from the Mac).

## Windows, in numbers

Measured on 30 December 2026. Built on the Mac Studio; run on a Windows 11 machine with an ARM processor, which
runs x64 programs through Windows' own emulation. Not run on an x64 processor.

- `sangre build sample/sync --target windows-x64` gives `sync.exe`, 3,893,760 bytes, with nothing to install on
  Windows. Hello is 250,880 bytes.
- The hub-and-two-nodes demo (`sample/sync/demo.cmd`) prints the same 24 lines on Windows as on the Mac;
  `test.sh` compares them when `SANGRE_WINDOWS_HOST` is set.
- A server on `Http.ServeMany` that asks itself answered there too.
- The way: Blood writes the program as LLVM code, clang compiles it for Windows and MinGW-w64 links it. It is
  how [BloodASR](https://github.com/SaddexRnx/BloodASR) builds its Windows app.
- Not tried on Windows: the balancer demo and the SyncFramework demo (their scripts are for bash), and a mixed
  run with a Mac or Linux node.

## Goal 5 in numbers

Measured on 30 December 2026, Mac Studio, all five programs on the one machine.

- The balancer is 30 lines of C# in [Node.cs](../sample/sync/Node.cs) (`Balance`): each request goes to the next
  node, and past a node that does not answer. A node that serves is 4 more lines: it takes the others' changes
  before a read and sends its own after a change. Nothing was added to the translator or the Blood runtime.
- One file of 2,589,313 bytes is hub, node and balancer; `DO` says which.
- `sample/sync/balance.sh` starts a hub, three nodes and the balancer, saves three customers through the one
  address (one lands on each node), reads the list three times (one answer from each node, all equal), stops node
  2, saves a fourth and reads three times, starts node 2 again and reads three times. Every request is answered,
  and node 2's first answer after coming back has the customer saved while it was away. Native and .NET print the
  same 36 lines; `test.sh` compares them. The whole run takes 1.6 seconds.
- 300 reads one after another through the balancer (each sent by a new `curl`): 15.9 ms each with three nodes
  up; 17.4 ms each with one stopped, 300 of 300 answered.
- Since `Http.ServeMany` the balancer passes on several requests at once. 304 reads sent by one client after
  another: 32 a second. Sent by eight clients at once: 134 a second, all answered, the three nodes working at the
  same time (each client request was a new `curl`).
- To film: run the script's steps by hand in one terminal, with the balancer's own output in a second one. It
  prints a line for each request, for example `GET /data/customer -> node 3` and `node 2 does not answer`.

## Goal 6 in numbers

Measured on 30 December 2026, Mac Studio. The server is `BIT.Data.Sync.AspNetCore` 3.0.0 from NuGet, unchanged.

- SyncFramework's wire is small: `POST Push` with a list of deltas, `GET Fetch?startIndex=&identity=`, and the
  server node's name in the header `NodeId`. A delta is `DeltaId`, `Identity`, `Index` (the server gives it),
  `Date`, `Epoch` and `Operation`, which is bytes.
- [SyncFramework.cs](../sample/sync/SyncFramework.cs) speaks it in 46 lines of C#, translated by Sangre. The
  translator got two small helpers for the bytes: `Json.Bytes` and `Json.FromBytes`.
- `sample/sync/syncframework.sh`: a native node saves Ana and José and syncs with the server; a .NET app fetches
  them with the library's own `SyncFrameworkHttpClient` and pushes Carla with it; node 1 and a new node 2 sync and
  both list all three. Native and .NET nodes print the same 24 lines; `test.sh` compares them.
- The limit: `Operation` is whatever the nodes agree on. Sangre's nodes put the change in it as
  `{"method":"PUT","path":"/customer/101","body":{...}}`. A node of SyncFramework's EF Core package puts SQL
  there: the two can share a server and pass each other's deltas on, but not apply them. The .NET app in the
  demo reads and writes Sangre's form.

## What is honest to say today

- Through a SyncFramework server a node sends no date of its own (the server stamps the delta), and the
  server's device tokens, snapshots and conflict judging were not tried.

- The balancer takes several requests at once (`Http.ServeMany`, up to eight threads), but it is itself one
  program: if it stops, the address stops. The hub is one program too; while it is away the nodes still answer,
  each from what it has. A hub or a node answers one request at a time, because each reads and then writes its
  store.
- A node on a machine that is switched off is waited for on every turn until the connection gives up; the
  balancer does not remember who is away. Tested with stopped programs on one machine, where that is instant.

- Nodes sync through one hub: when told to (`Deltas.Sync`), or around each request when they serve. No hub takes
  over from another.
- Two nodes changing the same document between two syncs is not settled: the nodes can end up different.
- Tested between a Mac and one Linux x64 machine, with no encryption of its own (an SSH tunnel carried it).
- A field is text, a number or a bool; an object inside an object is not saved yet.

## Goal 11 in numbers

- 2,522 pairs of points (random, close together, almost opposite, poles, the date line): every distance is within
  a millimetre of what PostGIS 3.7 answers with `ST_Distance` on geography. Unrounded, the largest difference is
  0.16 mm. The native program and .NET print the same 2,530 lines.
- The formula is Vincenty's on the WGS84 ellipsoid. Where it does not settle (points almost opposite each other)
  the same equation is solved by halving; exactly opposite points have their own case.
- `distanceMetres` is given to the millimetre (`6884.514`); PostGIS gives `6884.51406873`.
- Singular's refusal texts for `near` and `bbox` are word for word. Its `near` reads `1e3` and `+5`; here only plain decimals.
- Found on the way: Singular's own SQL for `bbox` tests `geography && envelope` first, and a geography envelope has
  great-circle edges. Asked on PostGIS with that operator, `bbox=-45,45,45,60` misses longitude 0, latitude 46 (Singular itself was not run). The Sangre
  program does, as the documented contract says.
- Not yet: an index (both searches read the whole collection), lines and areas, two documents at the same
  distance come in the order they were added and not by key.
