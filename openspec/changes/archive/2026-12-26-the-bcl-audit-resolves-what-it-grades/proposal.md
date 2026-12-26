## Why

#3034, a Task under #160 (Instruments that fail, not warn). The BCL audit transpiles a probe for every member of the
.NET surface a component may touch and records a verdict for each. It graded a probe `eq`, a member the runtime answers,
when the JavaScript merely contained `$eq.`, and never asked whether the runtime has the member the path names. The date
strategies wrote the path from the member's name whether or not the twin carried it, so nine members nobody had written
(`DateTime.Compare`, `DateTime.FromOADate`, `TimeSpan.Equals` and six more) stood in the record as covered, each one a
TypeError on the page. #839 gave five of them twins and refused the other four at the build. The audit that had passed
them did not change.

## What Changes

- Every `$eq` path a probe's JavaScript names is resolved against the runtime the server serves, under the embedded bun.
  One that resolves to nothing is a verdict of its own, `missing:$eq.…`, and the audit fails on it, naming the member and
  the path, when the record is regenerated too.
- A name every JavaScript function or object answers (`length`, `toString`) is not taken for the runtime's.
- Every helper path the compiler declares (`Eq`) is resolved the same way, whether or not a probe reaches it.
- A probe eqc wrote no body for fails the audit, where it read as `native`.
- The audit and its record move to the conformance suite, which has the engine, the build edge that keeps the served
  bundle current, and the record's other reader.

A developer writes nothing, and neither the public surface nor the developer surface moves. The parts reached are the
tests alone: the record's verdicts are what they were.

Principles followed: an instrument that fails, not one that warns, and the shipped artefact is the one asked.

## Capabilities

### New Capabilities

### Modified Capabilities

- `transpiler-bcl`: the JavaScript a .NET member becomes names only what the served runtime has, and the audit holds it.

## Impact

- `tests/eQuantic.UI.Conformance.Tests/BclSurfaceAuditTests.cs` and `bcl-surface.baseline.txt`, moved from
  `tests/eQuantic.UI.Compiler.Tests/Coverage/`.
- `tests/eQuantic.UI.Conformance.Tests/Infrastructure/RuntimePaths.cs` and `RuntimePathsTests.cs` (new).
