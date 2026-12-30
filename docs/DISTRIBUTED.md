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
| 4 | **The same server on Linux.** `sangre build --target linux-x64`. | The file built on the Mac running on a Linux box, with its size. | |
| 5 | **Many nodes behind one address.** A balancer in front, nodes that sync. | Requests keep being answered while a node is stopped on camera. | |
| 6 | **Talk to the SyncFramework server that exists.** The same wire format as `BIT.Data.Sync`. | A .NET app and a Sangre program syncing through one server. | To be judged after reading its protocol |
| 7 | **The same pixels everywhere.** One window rendered on two systems, the pictures compared. | Two screenshots and the count of pixels that differ. | Fonts are the open question |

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

## What is honest to say today

- Nodes sync when they are told to (`Deltas.Sync`), through one hub. There is no balancer and no hub that takes
  over from another yet: goals 4 and 5.
- Two nodes changing the same document between two syncs is not settled: the nodes can end up different.
- Tested on one Mac, over the loopback address, with no encryption.
- A field is text, a number or a bool; an object inside an object is not saved yet.
