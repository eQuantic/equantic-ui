# Proposal

Closes #2425, a Task under #2069 ("The transpiler's fences hold on every path, part six").

## Why

`SizeValue`'s conversion from a number is `[ConversionPassesThrough]`: eqc never called it in the browser and handed the
receiver the number, because the vocabulary's hand-written twins normalize it with `SizeValue.from`. Code eqc writes
normalizes nothing. A component it transpiles holds what its C# is handed: `CodeEditor(height: 300)` left `this.height`
holding `300`, where .NET holds `SizeValue.Fixed(300)`. The same held for a local, a parameter, a returned value, an
array element, an explicit cast and a `foreach` variable in a page: `SizeValue s = 300; return s.Kind;` answered nothing
in the browser and `Fixed` in .NET. `TileLength`'s conversion, the other pass-through, did the same.

Seventeen members of the transpiled assemblies take a size today (`CodeEditor.Height`, `ListView.Width`,
`Spreadsheet.Width`, and the factories that hand theirs on). Only `CodeEditor` and `CodeDiff` read theirs, and read it
right by accident, since a number's `kind` is never `'hug'`. The next component that reads `Width.Value` or switches on
the kind reads a number as nothing.

## What Changes

- eqc calls a pass-through conversion, as it calls every other vocabulary conversion, wherever its value is not handed
  to the construction of a type whose twin is written by hand. Handed straight to a node twin's construction (an
  argument of its constructor, a member its initializer or a `with` assigns), the number still passes through, and
  the twin normalizes it. A method's argument and a member assigned after the twin was built run no construction, so
  the conversion is called there.
- The runtime's `SizeValue` and `TileLength` twins carry the static the conversion is called as, `fromFloat`, which
  makes the fixed size, and refuses the negative length the C# operator refuses.
- `VocabularyConversionTests` holds every vocabulary conversion to its twin's static, the pass-throughs included, and
  still holds a pass-through to saying why.

For a developer: nothing to write. A size given in dp to a component, a local or a parameter is the size .NET holds,
in the browser too.

## Parts reached

- eqc: `UserDefinedOperators` decides by where the value lands, which `ValueFlow` and the cast strategy hand it from the
  bound tree. `eQuantic.UI.Compiler` is a tool assembly, so its surface is not promised.
- The runtime: `value-types.ts` and `vocabulary.ts`, which the Server bundles. No contract and no developer surface
  moves.

## Principles

- The structural fix, as the issue asks: one rule in eqc, where the conversion is decided, rather than a normalization
  in each transpiled component.
- PROVING: the conformance cases run both sides and fail with main's eqc, and with the most plausible wrong fix, which
  passes the number through into every runtime type and forgets that the component library's twins are transpiled.
- The conformance harness references the component library on both sides, as the SDK hands it to every app, so a case
  can build a component whose twin eqc transpiled. A reference brings no name into scope, so every other case reads
  what it read before.
