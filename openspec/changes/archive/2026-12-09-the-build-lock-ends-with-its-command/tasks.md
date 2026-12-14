# Tasks

## 1. Measured

- [x] 1.1 A real `dotnet build` of a small project through main's wrapper, with node reuse and the compiler server on and a node handshake salt of its own. Verify: once the wrapper returned, `lsof` names an MSBuild node with parent 1 holding the lock

## 2. The holder

- [x] 2.1 A self-test case whose command leaves a detached `sleep` running and exits. Verify: on main's wrapper it fails ("a process the command left running still held the lock after the command ended")
- [x] 2.2 The wrapper runs a holder (`--hold`) that keeps the locked file and starts the command with every other descriptor closed. Verify: the self-test passes whole, the killed wrapper's case and the signal cases included
- [x] 2.3 The measurement of 1.1 through the fixed wrapper, its own salt. Verify: the build leaves its node running, and `lsof` names nothing holding the lock

## 3. Documentation

- [x] 3.1 The pipeline skill's paragraph on the lock, and `session-pipelines`' requirement
- [x] 3.2 One ledger entry under `docs/ledger/` citing #1570
