# Proposal

Closes #2339, a sub-issue of #2194 (a page downloads only what it uses).

## Why

Every page downloads every .NET semantic the compiler can emit a call to: the calendar and the date reader, the decimal, the
sorted collections, LINQ, the base conversions. In the core as it stands after #2341, they are 237,417 of its 592,085 module
bytes. A page that shows a title and a button uses a few hundred of them.

## What Changes

- eqc imports each semantic a module calls from the module of the runtime's set that holds it, the way it already imports a
  component. The `$eq` object, one name that holds all of them, goes.
- A helper that takes any value (`format`, `Count`, `hydrate`) asks the value, and names no type. A date brings what formats,
  reads and hydrates it when a page's code builds one or its state holds one.
- A field's hydration names the restorer of its type, which the page then imports, in place of a tag the core looks up.

A developer writes nothing, and nothing of their code changes. A page that formats no date downloads no calendar.

## Impact

- eqc: the names in `CodeGen/Eq.cs`, `HydrationSpec`, `RuntimeImports`. The runtime: `eq.ts` goes, `utils/` is split by what a
  type owns, `modules.generated.json` gains the semantics' entries. The transpiled library is written again by its test.
- The conformance suite and the specs that name `$eq` read the names from one module of the tests' own.
- No public API of a contract assembly moves, and no setting. The text of an app's emitted modules does.
- `openspec/specs/served-runtime`, `openspec/specs/module-imports`.
