# Proposal

Closes #2403, a Bug under #2069.

## Why

The queue's `samples` job failed a group in "Edit to view": the second edit was not drawn in 300 seconds, so one edit of four was measured (run 49508309186). The same main had passed an hour before, so it read as a slow runner, and the failure named nothing of the save's path.

Run on a Mac with the server's lines kept, it failed every time. After the first save the hot-reload rebuild writes into the Server's `wwwroot/runtime`, dotnet watch reloads the projects, and it ends with "Cannot find the old value", thrown by Roslyn's `GeneratorDriver.ReplaceAdditionalText`, taking the app with it. Every project that declares its API carried `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` twice as additional files: `Directory.Build.targets` adds them, and so do the PublicApiAnalyzers package's targets.

## What Changes

- **Each project carries each additional file once.** `Directory.Build.targets` no longer adds the two files the package adds. It still adds `PublicAPI.Unshipped.*.txt`, which the package does not.
- **A guard.** `AdditionalFilesTests` asks MSBuild, at evaluation, for the additional files of every project of `src/` and of the web samples, and fails on a file a project carries twice, and on a `PublicAPI.Shipped.txt` that is not among a project's additional files.
- **The measure says how far a save got.** A save is waited for as long as its path moves, up to five minutes, and given up a minute after the server told the page or said the rebuild failed, a minute and a half after a save no rebuild took, and at once when dotnet watch has failed or exited. The failure names where the save stopped (no rebuild took it, the rebuild still running, the page not hearing the rebuild, a page that heard it and did not reload, or one that shows other text), what the browser shows, the stream's drops, and what dotnet watch and the server said. A save whose path ended without the screen showing it is made once more on the page loaded afresh, with a warning, and a second such save in one run fails it.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: hot reload does what `hot-reload` requires, and now does it after the first save of a session in the source tree too. What moves is the build's additional files and the queue's measure, so the change sets `skip_specs`.)

## Impact

- `Directory.Build.targets` (the PublicAPI additional files), `scripts/measure-edit-to-view.cs`.
- Tests: `AdditionalFilesTests` (Web).
- No public or developer surface moves. An app built from packages carries the analyzer of no project of this repository.
