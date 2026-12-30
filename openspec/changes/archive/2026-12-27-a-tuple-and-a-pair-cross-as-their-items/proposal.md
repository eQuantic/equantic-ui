# Proposal

Closes #3110, a sub-issue of #2901 (known defects before 1.0).

## Why

A value tuple's items are fields, which System.Text.Json leaves out, so a tuple crossed the wire as `{}`: a page whose prefetch filled one
drew it empty in the browser, a Server Action that answered one gave the page nothing, and one a page sent was refused. A `KeyValuePair`
crossed as an object, where the browser holds the array a dictionary yields. The build says to answer a tuple in place of a `ref` or an
`out` parameter (EQ2022, #3027), so the advice led to an answer that arrived empty. eqc already wrote the spec that rebuilds a tuple from an
array: nothing wrote the array.

## Prior art

- Flutter: a record is no value of `dart:convert`, which throws on one; an app writes its own `toJson`. Its platform channels
  (`StandardMessageCodec`) carry lists and maps, positional and by key.
- Blazor: `System.Text.Json` with its defaults, so a tuple crosses to JavaScript as `{}` and a component's persisted tuple comes back
  empty, unless the app turns `IncludeFields` on, and then it crosses as `item1`, `item2`.
- .NET MAUI: `Shell` passes objects by reference in one process. Nothing crosses.

Here both sides are ours, and the browser's form of a tuple is an array already, so it is what crosses. `IncludeFields` would write
`{"item1": …}`, which no code of the browser's reads, and would put every public field of an app's class on the wire with it.

## What Changes

- The wire writes and reads a value tuple as the array of its items, each as a value of its own type. The ones past the seventh, which .NET
  keeps in a tuple behind it, stand in the same array.
- It writes and reads a `KeyValuePair` as the array of its key and its value, and eqc says so (`{ pair: [key, value] }`), so the browser makes
  it the pair a dictionary yields, which answers to `.Key` and `.Value`.
- What a twin computes stays out of an item that is rebuilt on its twin, as it stays out of a list's.
- A Server Action may take a tuple or a pair of types it may take, and what they hold is validated as what a list holds, by the name .NET
  gives each item: `Item1.Name`, `Value.Name`. A dictionary is still not entered.

## Impact

- The server: `EqJson` (`PositionalConverter`), `TwinWire`, `ServerActionsEndpoint`, `ServerActionArgumentValidator`.
- eqc: `HydrationSpec`, and `BoundaryShape.IsPair`, which its strategies now share. The runtime: `hydrate.ts`.
- A client of the app's own that reads a pair the wire wrote as `{"key": …, "value": …}` reads `[key, value]` now.
- `openspec/specs/hydration-contract`, `server-actions` and `server-action-validation`.
- Principles: a page draws in the browser what the server drew.
