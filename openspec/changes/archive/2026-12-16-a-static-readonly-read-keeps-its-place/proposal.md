# Proposal

Closes #2470, a Task under #2448 (Spacing is a token the theme resolves), slice 4 of five. The change is
general to eqc and ships as its own pull request.

## Why

A named call written out of its signature's order holds each argument that does something in a
temporary, so the arguments run in the order they are written (#1071). `BoundArguments.PassedAsWritten`
excuses two kinds only: a compile-time constant and a lambda. A read of a `static readonly` field is
neither, so `Row(gap: Space.S2, children: [...])`, `Positioned(bottom: 0, start: EdgeInsets.Zero, ...)` or
any out-of-order call that passes `SizeValue.Fill` grows a `($n0 = ..., $n1 = ..., call($n1, $n0))` sequence in
the transpiled twin, for a value that cannot change and runs nothing. Slice 5 of #2448 turns the spacing
steps from `const` into `static readonly`, and with it every call that passes a step out of order.

## What Changes

- `BoundArguments.PassedAsWritten` passes a read of a `static readonly` field where it is written, as it
  does a constant, when the field's containing type declares no static constructor of its own. It reads
  that from the bound tree: the argument's operation is a field reference (through the implicit conversions;
  an explicit one can throw where it stands, a user-defined one is a call), and the field's symbol is static,
  read-only, not a constant, and its type is `beforefieldinit`: no static constructor in source, or the flag
  the type's definition carries where it is read from an assembly, which is how eqc reads the vocabulary. A
  name decides nothing.
- A field of a type WITH a static constructor keeps its temporary: .NET runs the constructor at the first
  access, so where among the arguments the field is read is seen. So does a static field that is not
  read-only, which an argument written after it may change.
- The transpiled pins that held such a temporary lose it and nothing else.

For a developer using the SDK: nothing changes in what they write or in what the page does. The twin of a
call that passes a `static readonly` field out of order is smaller. No part but eqc is reached, and neither
the public surface nor the developer surface moves.

## Principles

- A translation answers what .NET answers: the case with a static constructor is held to the same answer
  on both sides, and the likeliest wrong fix (every `static readonly` read is free) fails it.
- A decision from the semantic model, never from a name or a list.
- A predicate on a symbol is an extension method, not a static helper.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen/Strategies/BoundArguments.cs` (`Fixed`), a new
  `CodeGen/Extensions/FieldSymbolExtensions.cs`
- `tests/eQuantic.UI.Conformance.Tests/WrittenArgumentOrderConformanceTests.cs`, a new
  `tests/eQuantic.UI.Compiler.Tests/AStaticReadonlyReadKeepsItsPlaceTests.cs`, and the transpiled pins
- `openspec/specs/transpiler-expressions`: the requirement that a call evaluates its arguments in the order
  they are written
- An entry under `docs/ledger/`
