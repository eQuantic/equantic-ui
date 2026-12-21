# Tasks

## 1. Measured

- [x] 1.1 Find every reader of the committed maps. Verify: the Server's `ComposeRuntimeMap`, the twins' pins and `RuntimeSourceMapTests`, and nothing else
- [x] 1.2 The maps the runtime's project writes with `eqc twin-maps`, binding against its references. Verify: all of them are byte for byte the committed ones (191 on 2026-12-09, main's 508 on 2026-12-14)

## 2. The build writes them

- [x] 2.1 `RuntimeTwins` in the compiler, the twins' test going through it, `eqc twin-maps`, `WriteTwinMaps` in the runtime's project, the Server's edge to it, and the runtime's set composed with `--twin-maps`. Verify: a clean worktree builds
- [x] 2.2 The maps leave the tree, `.gitattributes` and `.gitignore`, the guard `NoSourceMapIsCommitted`. Verify: the guard fails with the maps committed
- [x] 2.3 The Server built from main and from this change. Verify: every served file of the runtime's set byte for byte the same, its 301 maps included
- [x] 2.4 The maps are written again when the compiler beside eqc changes, which leaves eqc.dll as it was (author review). Verify: after a comment in the compiler, `WriteTwinMaps` is skipped with the old inputs and runs with the new
- [x] 2.5 The Server asks the runtime's project for the maps with the reference's own global properties (review, round 2). Verify: in a build without `-c`, `WriteTwinMaps` runs on the instance the reference built, and eqc and the libraries are not built again by a second one
- [x] 2.6 What `WriteTwinMaps` watches is what eqc reads (`TwinMapInputsTests`), and `eqc compose-map`, with no caller since #2260, goes (review, round 2). Verify: the test fails with a library left out of the project's inputs, and with a folder RuntimeTwins does not read

## 3. Proof

- [x] 3.1 Two throwaway branches, each adding a component and its factory near the top of `UI.cs`, at different places, and writing the twins again, so each moves the C# lines of nearly every factory below it, merged into each other. Verify: no conflict in any file
- [x] 3.2 The full local suites

## 4. Documentation

- [x] 4.1 One ledger entry under `docs/ledger/` citing #2164
