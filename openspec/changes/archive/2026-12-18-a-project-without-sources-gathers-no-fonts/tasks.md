# Tasks

## 1. The target

- [x] 1.1 The read of the candidates in an item group conditioned on a candidate, in both SDKs' `EQuanticGoogleFonts`. Verify: a project with no `Compile` item builds

## 2. Proof

- [x] 2.1 `AProjectWithoutSourcesGathersNoFontsTests` runs each SDK's shipped target in a real MSBuild. Verify: the empty project fails with MSB4184 on main's targets and builds with the fix; the project whose sources name a family hands the fetch that file only, on both
- [x] 2.2 The real web SDK over a project with no `Compile` item, up to `AssignTargetPaths`. Verify: MSB4184 on main's targets, a build with the fix
- [x] 2.3 The ledger entry under `docs/ledger/`, citing #2519
- [x] 2.4 A project with no source file and a lock. Verify: the fetch still starts, and a guard on the whole target fails it
