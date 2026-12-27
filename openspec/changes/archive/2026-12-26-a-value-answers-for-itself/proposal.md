# Proposal

Closes #3044, the first slice of #2339 (a page downloads only the semantics it uses).

## Why

`format`, `ICollection<T>.Add`, the guards of an argument, `Convert` of an `object`, an unboxing and the hydration of a field
with no spec take any value, and each tested it against every class of the runtime it knew by name: the decimal, the five types
of a time, the sorted dictionary, the linked list. So whoever calls one of them downloads all of those classes, and the calendar
behind them, whatever its values are. The core calls every one of them.

## What Changes

- A value answers for itself. Each class carries what a helper asks of it, its text in a format, its sign, its .NET type, what
  adds to it and what restores it, under a symbol of a module that imports nothing (`utils/protocols.ts`). The helpers answer
  for JavaScript's own values and ask any other.
- The formatter is four modules by what each writes: the culture a text is written in, the numbers, the dates, and the front
  door, which names no type.
- A `DateTime` refused by an unboxing is named by .NET's name for it in a published app. The refusal read the class's name, which the
  bundler shortens, and said `Unable to cast object of type 'me'`.

A developer writes nothing, and nothing of their code changes.

## Impact

- The runtime: `utils/format.ts` and the classes and helpers of `utils/`. eqc: two branches that wrote a native `Date` for
  `DateTime.Now`, which another strategy has answered since the date had a twin, go with the native `Date` the formatter read.
- It frees next to nothing by itself, since `$eq` still holds every helper. It is what lets the next slices (#3045, #3046, #3047) free 156 KB of
  the core's module bytes.
- No public API of a contract assembly moves, no setting, and no emitted text.
- `openspec/specs/served-runtime`.
