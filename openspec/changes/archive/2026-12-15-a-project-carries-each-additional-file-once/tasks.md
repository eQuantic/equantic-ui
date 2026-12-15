# Tasks

## 1. Measured

- [x] 1.1 The failing run's log. Verify: the group was main and a test-only change, the same main passed twice before it, and the failure names nothing of the save's path
- [x] 1.2 The measure on a Mac with the server's lines kept. Verify: dotnet watch ends in Roslyn's `GeneratorDriver.ReplaceAdditionalText` after the first save's rebuild reloads the projects, on every run
- [x] 1.3 The additional files at evaluation. Verify: two duplicated per project on main, none with the fix

## 2. Fixed

- [x] 2.1 `Directory.Build.targets` adds the PublicAPI files the package does not. Verify: RS0016 fires on an undeclared public member and RS0017 on a declared one that is gone
- [x] 2.2 `AdditionalFilesTests`. Verify: it fails with main's `Directory.Build.targets` and with a project's `PublicAPI.Shipped.txt` removed from its additional files, and passes with the fix
- [x] 2.3 The measure names the path a save stopped on, and dotnet watch's failure at once. Verify: with main's targets it fails naming the crash, without waiting

## 3. Proof

- [x] 3.1 The measure on a Mac with the fix. Verify: four edits of four, twice, and no crash

## 4. Documentation

- [x] 4.1 One ledger entry under `docs/ledger/` citing #2403
