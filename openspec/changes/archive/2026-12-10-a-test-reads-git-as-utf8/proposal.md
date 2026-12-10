# Proposal

Closes #2172, a Bug under #2069.

## Why

On a Windows host five cases failed that pass on Linux and macOS: `CodeDiffSourceTests` and `CodePatchTests` against git
on real files. Measured on Windows 11 with the console's code page at 437:

- `ChildProcess.Run` reads a program's streams in the encoding it is handed, and with none .NET reads them on Windows in
  the console's code page, where Linux and macOS read UTF-8.
- Git writes what it holds as bytes: a file's content as the file holds it, and paths and commit messages in UTF-8, its
  default for both. So a source line holding "—" (E2 80 94) arrived as "ΓÇö".
- The cases write what `git show` gave them to disk and run `git diff --no-index` on it, so the patch they parse was
  mangled twice ("╬ô├ç├╢") against a file read once, and lines that are equal compared unequal.

CI's Windows job does not see it: its checkout is two commits deep, the commits these cases read are absent, and they
skip. Nine more files ran git the same way and passed only because what they compared was ASCII.

`scripts/roadmap.py` stopped on the same host for the same reason: Python reads a program's output in the locale's code
page (cp1252), and the board's first answer holding a byte cp1252 lacks raised `UnicodeDecodeError`.

## What Changes

- `tests/Shared/ChildProcess.cs`: `ChildProcess.Git` runs git as `Run` starts a program, both streams read as UTF-8.
- Every test that ran git with `ChildProcess.Run` (fourteen calls in twelve files) goes through `ChildProcess.Git`.
- `ChildProcessTests.NoTestRunsGitButAsGitWritesIt` fails on a `ChildProcess.Run` or `ChildProcess.Started` of git
  anywhere in the suites, naming the file, and a theory holds the guard's reading both ways.
- `scripts/roadmap_board.py` reads what `gh api graphql` and `git log` write as UTF-8.
- Nothing a developer using the SDK writes or meets changes.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the change is in the test suites and a board script alone, and no requirement of the product moves, so the
change sets `skip_specs`.)

## Impact

- **Tests**: the Web, Server and native engine suites, the projects that run git.
- **Scripts**: `scripts/roadmap.py`, through `scripts/roadmap_board.py`, and `scripts/new-issue.py`, which reads the
  board through the same `gql`.
- **Public surface**: none. The developer surface does not move.
