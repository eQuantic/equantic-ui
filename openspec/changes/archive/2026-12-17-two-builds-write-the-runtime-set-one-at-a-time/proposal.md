# Proposal

Closes #2473, a Bug under #2069 ("The transpiler's fences hold on every path, part six"). Found in #2466's review round.

## Why

Two builds of the Server from one checkout at the same time, in different configurations, share the runtime set's
scratch folder (`src/eQuantic.UI.Runtime/obj/runtime-set`) and its served folder (`src/eQuantic.UI.Server/wwwroot/runtime`).
`dotnet watch` rebuilding Debug while `dotnet test -c Release` builds the Server is one such pair. Each `eqc runtime-set`
deleted the scratch folder the other's bun was still reading, and both wrote the one served folder, so one of them
failed: measured, two runs started together into the same folders fail with bun refusing the set.

Anyone building the framework from its source tree meets it. An app built from packages builds no Server, so it does not.

## What Changes

- `eqc runtime-set` holds each folder it writes, the scratch folder and the served one, for its whole run. The lock is a
  file in the user's own data folder, named by a hash of the folder's identity, opened with no sharing, which .NET
  makes an exclusive lock on every system and the system releases when the process ends. The identity is the path with
  every link resolved and its case folded, so a checkout reached through a link, as `~/projects/…` is on the machine
  this was measured on, is one lock with the path the link leads to. The two are taken in one order, so two runs never
  each hold one and wait for the other.
- A second build waits for the first, saying so in its log, then finds the set already in place: the served folder is
  written file by file, a file of the same bytes left alone (#2416), so it writes nothing.
- A build that cannot hold a folder within ten minutes fails, naming the folder and the process holding it, from a note
  the holder writes beside the lock. A note whose process has ended is said to be one.

The issue asked for a scratch folder per configuration and a served folder per configuration or written atomically.
This holds the two shared folders instead, for three reasons, each measured or read in the tree:

- The set does not differ by configuration. Debug's eqc and Release's write the same 662 files, byte for byte, so one
  served folder serves both, and each server serves the copy embedded in its own assembly.
- A scratch folder per configuration fixes half of it. It has to stay a sibling of today's, at the same depth, since bun
  names a chunk by a hash of its modules' paths from the folder it runs in, and one under the configuration's own `obj`
  folder renames every chunk against the commit the runtime's budget measures. And the served folder stays shared, so
  the two runs still write it at once. The lock covers both folders with one mechanism.
- A served folder per configuration moves a path the SDK, the package and the conformance harness all read, and an
  atomic swap of the whole folder would undo #2416, which writes only the files that changed so `dotnet watch` sees none.

For a developer building the framework: two configurations at once both succeed, the second a few seconds later.

## Parts reached

- eqc: `RuntimeSetLock`, new, and `RuntimeSetBuild.Run`, which holds the two folders. `eQuantic.UI.Compiler` is a tool
  assembly, so its surface is not promised. No contract and no developer surface moves.
- The Server's tests reference the compiler, to hold a folder as another build would.

## Principles

- The mechanism .NET already has: a file opened with no sharing is the lock NuGet's concurrency utilities use for the
  same problem, keyed by a hash of the path they guard, and the system releases it with its process, so a killed build
  leaves nothing behind.
- An instrument that fails: a build that cannot hold a folder fails with a message, it never hangs `dotnet watch`.
