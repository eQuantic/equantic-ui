# A member the app answers is read once

Closes #3058, a sub-issue of #2901.

## Why

An app's class can answer for a member .NET declares: it overrides `Exception.Message`, or implements
`IReadOnlyCollection<int>.Count`. Where the code reads that member through .NET's type, the app's getter ran more often in the
browser than in .NET:

- **A pattern read it at every mention.** `Exception e; e is { Message: "a" or "b" }` ran the app's `Message` twice, and
  `IReadOnlyCollection<int> xs; xs is { Count: 1 or 3 }` ran its `Count` four times. Since #1150 a pattern reads a member once,
  but only where the member or the value's type is the app's. Through .NET's type it was left as it was, because holding every
  such member would have held each `{ Count: > 0 }` of the components.
- **The runtime read a count twice for one read of it.** `xs.Count` through an interface, `xs[^1]`, and a set, a queue, a stack
  or a dictionary sized by a collection asked the count for its type and again for its value. A copy also asked the count of a
  type that is no `ICollection<T>`, which .NET only walks.

A getter that counts, logs, reads a clock or answers something else the second time gives another result, with nothing said.

## What Changes

- A pattern reads a member an override or an implementation may answer for once, whoever declares it: .NET, the SDK, a package
  or the app.
- A member an operation mentions once is written where it is mentioned, the app's own getters included. So `{ Count: > 0 }`
  holds nothing, and a pattern that read the app's getter at one place loses the arrow and the temporary it had.
- The runtime reads a collection's `Count` once, and only where .NET reads it.

Nothing changes in the C# a developer writes, and no public surface moves.

## Impact

- Specs: `transpiler-expressions`, "A pattern reads each member it tests once", modified; `runtime-collections`, one requirement
  added.
- eqc: `MatchParts`, which settles each member once the operation is written, `PatternConverter`, and the three strategies that
  write an operation, `IsPatternStrategy`, `SwitchExpressionStrategy` and `SwitchStatementStrategy`.
- The runtime: `count` in `collections.ts` and `collectionCount` in `slots.ts`.
- Photon runs the C# itself and was never affected.
- Principles: §6, how Dart solves it was read in its front end's source; §9, the count of mentions is asked of the text the
  operation wrote, in one place, where a list of the types that may answer would have been a guess.
