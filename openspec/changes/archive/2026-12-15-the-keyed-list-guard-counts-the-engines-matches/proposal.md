# Proposal

Closes #2072, a Bug under #2069.

## Why

#1505's guard against a keyed list replaced at n² cost ran on two engines. On the transpiled engine, #2050 made it count the comparisons it makes. The .NET half, `KeyedListPerfTests`, still built 10,000 keyed members, replaced every one, and asserted that the best of three replacements, divided by the best of three builds, stayed under 20, each timed with a `Stopwatch`.

A ratio of two wall-clock times answers to the machine's load, and a wider ceiling only moves the load at which it fails. Under the load the local suites run at (a load average of 350 to 600, measured on 2026-11-30), the twin of this test failed once, and this one could fail the same way. Its red would then say nothing about the change under test.

The transpiled half counted by replacing `Element.canUpdate` from the test script. That is a patch of the test's own, which the .NET side cannot make: a static method cannot be replaced there.

## What Changes

- **The owner counts its comparisons.**
  - `BuildOwner.Comparisons` is an `int`, like `Marks`, so the twin counts with an integer rather than a BigInt. It counts every comparison the engine makes of an old node with a new one.
  - The count goes through `BuildOwner.CanUpdate`, an internal method that every match calls:
    - the root, in `Build`;
    - a parked or held global key, in `Take`;
    - a child, in `Element.UpdateChild`;
    - the keyed and indexed matching of `NodeElement`, `NextUnclaimed` and the arm carried across.
  - The type-and-key rule moves there from `Element.CanUpdate`, which goes, so no match can skip the count.
  - There is no test-only branch in the hot path.
- **Both halves of the guard read that count.**
  - `KeyedListMatchingTests` replaces `KeyedListPerfTests`. It builds 2,000 keyed members, replaces every one (every key changed, or every key kept with a member of another type), and asserts the count's growth is between `1 + (keysKept ? 2000 : 0)` and `2001`.
  - The transpiled half reads `owner.comparisons` and no longer replaces `Element.canUpdate`.
  - With #1505's walk put back, the count is 4,000,001 and 4,002,001, and both cases fail.
- **The served runtime grows by 25 bytes gzipped:** the counter and the method in the twin. The growth is recorded with what it bought.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `element-tree`: "A position keeps its stateful instance" says the owner counts its comparisons, and its scenario "Every member of a long list replaced" asserts a count, not a ratio of times.

## Impact

- **`src/eQuantic.UI.Primitives`:** `BuildOwner`, `Element`, `NodeElement`, and their twins in `src/eQuantic.UI.Runtime/src/shared/components`.
- **Public surface:** it grows by `BuildOwner.Comparisons.get -> int`, an addition to a contract assembly. Nothing goes, so an upgrading app meets no break.
- **Tests:** `KeyedListMatchingTests` (Native.Engine), `ElementEngineTwinTests` (Conformance), and the served runtime's budget (Server).
- **Principles:**
  - "an instrument that fails beats one that warns": both halves fail on #1505's walk, the same on every machine;
  - "prefer the structural fix to the patch": the count is the engine's own, not a test's replacement of a static method.
