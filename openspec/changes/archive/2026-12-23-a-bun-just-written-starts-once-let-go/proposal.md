# Proposal

Closes #2805.

## Why

On Linux, eqc could fail to start the bun it was handed, with "Text file busy". Linux refuses to start a file any process
holds open for writing, and a process forked while the file was being written holds it until it execs. #2680 made the
SDKs' `RunProgram` wait for that, and eqc starts bun by itself, so its bundle and the runtime's set did not. It put a
healthy pull request out of the merge queue, on a test that hands `ModuleBundler` a program it has just written, which is
what a build does with the bun it unpacks.

## Prior art

- **.NET** meets it in its own tests: the harness that starts the host's programs starts one again, up to four times, while
  Linux answers "Text file busy" (dotnet/runtime#58964). Here it is the product that starts what it has just written, so
  the retry is in the product, by the error's number and not by its message, and bounded by time.
- **Flutter**'s tool updates its artifacts under a lock of its cache, and its source holds no retry of a busy program.
- **The tests' own helper** has started a busy program again since #1206.

## What Changes

- `BusyProgram`, one source under `src/Shared`, starts a program again while Linux answers that it is busy, on that error
  alone and for ten seconds at most. The SDKs' tasks, eqc and the package that hydrates a page in a test compile it in.
- `RunProgram` keeps no retry of its own.
- A guard reads the product's source and fails on a program started around it, but for the files that start `dotnet`.

## Capabilities

### Modified Capabilities

- `build-programs`: a bun eqc starts, and one a test hydrates a page with, starts once nothing holds it open for writing.
