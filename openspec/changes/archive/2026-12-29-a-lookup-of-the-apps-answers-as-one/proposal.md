## Why

Closes #3306, a bug under #3142, found while a type test of a lookup was proved for #3163. eqc took every
`System.Linq.ILookup<TKey, TElement>` as what `ToLookup` makes, which is the array of its groups in the browser, and wrote
its three members for that array: `held.length`, `held.some(…)` and `held.find(…)`. A class of the app's implements the
interface as readily and has `count`, `contains` and `item` instead. Measured on both sides, with a class of one group held
as the interface:

| C# | .NET | browser |
| --- | --- | --- |
| `held.Count` | `1` | nothing (`undefined`) |
| `held.Contains("a")` | `True` | threw |
| `held["a"]` in a `foreach` | `1` | threw |

Held as its own class the same value answered as .NET does, and a `foreach` over it did in both.

## What Changes

For a developer using the SDK, nothing to write: a class of theirs held as an `ILookup` answers in the browser what it
answers in .NET.

- **A value held as `ILookup` is asked what it is when a member is read**: the array of groups is searched by its keys, as
  today, and anything else answers through its own `Contains` or indexer.
- **`Count` over the interface goes through the helper that counts a collection's face**, as `IReadOnlyList<T>.Count` does.
- **A value held as `Lookup<TKey, TElement>` keeps the text it has**: .NET's class has no public constructor, so only
  `ToLookup` makes one, and its value is always the array.

This is how `IList<T>` and `IReadOnlyList<T>` are read already (#586). Nothing is added to the runtime, and no public surface
changes.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-sequences`: a lookup's members answer over a class of the app's held as the interface.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen/Strategies/Linq/LookupStrategy.cs`, `Strategies/CountSpelling.cs`,
  `Extensions/TypeSymbolExtensions.cs`
- `tests/eQuantic.UI.Conformance.Tests/ALookupOfTheAppsConformanceTests.cs`, and the shapes the runtime's strict `tsc` reads
- The wiki's SupportedFeatures page, in the five languages it is written in
