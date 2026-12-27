# Proposal

Closes #2203, under #2069 ("The transpiler's fences hold on every path, part six"). Met by #987, which rewrote both
spots to avoid them.

## Why

A twin annotated two shapes with enum types TypeScript does not have, and the runtime's own type check refused them
while the transpilation tests and the bundle passed:

- **A private enum nested in a class** (`private enum Kind { Copy, Numbers }` in a sheet's class). The twin
  annotated the field `$KindValue` and imported it from `../runtime-exports`, which no generator writes: the runtime
  writes the union of every top-level non-flags enum (`EnumUnionsTsGenerator.UnionsIn`), and a nested enum is its
  owner's. Measured: with the probe class in `eQuantic.UI.Sheet`, the runtime's `tsc` fails with TS2305.
- **A static field holding an array of a public enum.** Already annotated with the union (`$SheetErrorValue[]`) and
  imported, on today's main: measured, and pinned here.

## What Changes

- A twin names an enum's union only where the runtime writes one: a top-level, non-`file` enum of the vocabulary. A
  nested enum and a `file` enum cross as the member string they are, as an app's own enum does.

For a developer: nothing to write. A library type of the SDK's with a nested enum builds a runtime that type-checks.

## Parts reached

- eqc: `TypeScriptEmitter.VocabularyUnionFor`, the one question every annotation path asks (`TsStandIn`, an array's
  element, a local's type).
