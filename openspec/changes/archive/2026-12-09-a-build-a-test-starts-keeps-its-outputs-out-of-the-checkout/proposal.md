# Proposal

Closes #2011, a Bug under #2069.

## Why

The merge queue's macOS job failed once with `CS0009` on the reference assembly of the checkout's own
`src/eQuantic.UI.Primitives`: a build read it while another was still writing it. Measured (#2011):

- The binary logs of 20 local rounds under a load of up to 376 show that `ReleaseContractTests`
  builds a probe project against `src/eQuantic.UI.Native.Engine` in Debug, which compiles the engine
  and `eQuantic.UI.Primitives` into the checkout's own `obj` and `bin`, and that build started in the
  same second as another test's. Every test build that reaches a project of the checkout writes the
  same outputs, and nothing kept two of them from compiling the same project at once.
- One build compiling a referenced project twice is not the cause: each complete build in those logs
  has one configuration of the referenced project and one `CoreCompile`.
- The same job also failed on reference assemblies of a test's own temporary projects, which no other
  build writes. That case is not explained by either cause, did not come back in 62 macOS jobs and ten
  measured rounds, and is kept as #2094.

## What Changes

- `tests/Shared/ChildProcess.cs`: every `dotnet` a test starts runs with a recorder MSBuild imports
  into each project it builds (`CustomBeforeMicrosoftCommonTargets`, and its cross-targeting twin). It
  writes, before any other target of the project, the project's path and where it keeps its outputs,
  read from the project's own evaluation. After the run, `Dotnet` fails, whatever the build answered,
  when any of those outputs lies inside the checkout, naming each project and path and saying what to
  hand the build instead.
- The cases that ran MSBuild on a project of the checkout hand the build a folder of their own with
  `-p:ArtifactsPath=`, .NET's own way to take every project's `obj`, `bin` and restore output
  elsewhere: `ReleaseContractTests` (the probe over the native engine, and the stable-version rule run
  on a contract project) and `ReadmeCapturesTests` (the package readme written from
  `eQuantic.UI.Primitives`).
- Nothing a developer using the SDK writes or meets changes.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the change is in the test suites alone, and no requirement of the product moves, so the change
sets `skip_specs`.)

## Impact

- **Tests**: every suite that links `ChildProcess` (Web, Server, Conformance, Design, native engine).
- **Public surface**: none. The developer surface does not move.
