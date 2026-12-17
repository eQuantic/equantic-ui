# Tasks

## 1. Measured

- [x] 1.1 Two runs of `eqc runtime-set` started together into the same folders. Verify: one fails, bun refusing the set
- [x] 1.2 The set Debug's eqc writes against the one Release's writes. Verify: the same 662 files, byte for byte

## 2. Fixed

- [x] 2.1 `RuntimeSetLock`, a file opened with no sharing, named by a hash of the folder's path, with a note of its holder
- [x] 2.2 `RuntimeSetBuild.Run` holds the scratch folder and the served one, in one order, for the whole run

## 3. Proof

- [x] 3.1 `TwoBuildsOfTheRuntimeSetTests` both ways: a run waits while another holds the served folder, and two runs at
  once both succeed. Verify: with no lock both fail, and with the scratch folder held alone the first fails
- [x] 3.2 The timeout names the folder and its holder, and a note whose process has ended says so
- [x] 3.3 One folder named two ways, through a link or in another case, is one lock. Verify: it fails with the path
  as written, with the case kept and with the links kept
- [x] 3.4 The full .NET suites: Compiler, Web, Server and Conformance

## 4. Documentation

- [x] 4.1 One ledger entry under `docs/ledger/` citing #2473
