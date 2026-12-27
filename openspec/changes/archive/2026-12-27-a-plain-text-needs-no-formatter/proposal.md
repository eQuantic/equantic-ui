# Proposal

Closes #3045, the second slice of #2339 (a page downloads only the semantics it uses).

## Why

`$"{count}"` of an `int` compiled to `$eq.text.format(count, null, undefined, undefined, 'int32')`: a call of .NET's formatter that
says there is no format. The formatter carries the number pictures, the currencies and the exact digits of a double, and a page
that writes a count has to be served all of them. The same call is what a concatenation, a `ToString()`, a record's text and an
aligned hole write.

## What Changes

- eqc writes a value C# gives no format as `$eq.text.plain(count, 'int32')`, and an alignment as `$eq.text.aligned(…, 5)`. Neither
  reaches the formatter, which is called by a format string alone.
- In the runtime, a value's own text is a module (`utils/plain-text.ts`): the digits a number has, in the culture's symbols, a
  bool's words, and what any other value answers for itself.
- `Math.Round` and `MathF.Round` leave the rest of .NET's mathematics (`utils/rounding.ts`): the core rounds colours and sizes, and
  brought `SinPi` and the fused multiply-add to do it.

A developer writes nothing, and every text is the one it was.

## Impact

- eqc: `StringConversion`, the interpolated string and `ToString`. The runtime: `utils/format.ts`, `utils/number-text.ts`,
  `utils/dotnet-math.ts` and what reads them.
- It frees next to nothing by itself, since `$eq` still holds every helper (#3046 and #3047 free it). The text a page's module
  carries is shorter by one `null, undefined, undefined` for every number it writes.
- `eQuantic.UI.Compiler.CodeGen.Eq` gains two names, a tool's surface. No contract assembly moves.
- `openspec/specs/served-runtime` and `openspec/specs/transpiler-expressions`.
