# Tasks

## 1. Measured

- [x] 1.1 Ten full Web.Tests rounds on the macOS runner, the tree's Debug outputs deleted before each (run 47532247999). Verify: no `CS0009` in any round, and 62 `test (macos-latest)` jobs passed since 2026-11-29 against the one failure
- [x] 1.2 Read the binary logs of 20 local rounds under a load of up to 376. Verify: one configuration and one `CoreCompile` of a referenced project per build, and `ReleaseContractTests`' probe compiling `src/eQuantic.UI.Primitives` and `src/eQuantic.UI.Native.Engine` into the checkout's own outputs in the same second as another test's build

## 2. The guard

- [x] 2.1 `ChildProcess.Dotnet` runs every `dotnet` with a recorder in `CustomBeforeMicrosoftCommonTargets` and its cross-targeting twin, which writes each project's path and outputs from its own evaluation before any other target, and fails when one lies inside the checkout. Verify: on the tree before the fix it fails eleven cases (eight runs of the stable-version rule, two package readmes, the native-track probe), naming each project and path
- [x] 2.2 `ChildProcessTests`: a run of `GetTargetPath` on `src/eQuantic.UI.Primitives` fails naming its `obj`, and passes with `-p:ArtifactsPath=`, the project's output in that folder. Verify: on main's `ChildProcess` the case fails, as nothing stops the run

## 3. The fix

- [x] 3.1 `ReleaseContractTests` and `ReadmeCapturesTests` hand `-p:ArtifactsPath=` with a folder of the case's own, and the native-track probe moves into a folder of its own beside it. Verify: the twenty cases of the two classes and the guard's case pass

## 4. Proof and documentation

- [x] 4.1 The full local suites: Compiler, Web, Server, Design, native engine and Conformance whole
- [x] 4.2 One ledger entry under `docs/ledger/` citing #2011
