# Proposal

Closes #3165, a sub-issue of #3142 (known defects before 1.0).

## Why

A page's state, a Server Action's answer and a topic's payload are JSON, and JSON has no place for the type of a value. Where the member's own
type says what it holds, eqc describes it and the browser rebuilds it. Where the member is an `object`, an `IComparable` or a type parameter,
nothing did: a long arrived as a text, a `DateOnly` as `2026-12-31`, an enum's member as `inProgress`, a pair as an array and a record of the
app's as an object with no class. `(long)_total + 1` threw, `$"{_day}"` wrote a text .NET never writes, `_status is Status` was false and
`((KeyValuePair<string, int>)_best).Key` was `undefined`, with nothing said at build or while the page was served.

## Prior art

- Flutter: a page and its state live in one process, so nothing crosses. Its restoration, which writes state down, takes one typed property for
  each kind of value (`RestorableInt`, `RestorableDateTime`) and has none for `Object`: what is written says its type by the property's.
- Blazor: the parameters of an interactive WebAssembly component are written with the name of each one's type and assembly beside it, and the
  browser looks the name up in the assemblies it loaded. `[PersistentState]` reads by the declared type, so an `object` comes back as a
  `JsonElement`.
- .NET MAUI: the same process; its Blazor hybrid has the page in .NET too.

Ours writes the type beside the value, as Blazor does, and differs in the lookup. The browser has no assemblies to search, and a table of every
type of the app would send each page the names and the modules of types it does not use. So eqc writes, for each component, the types its own
code names where it holds a value so, and the server writes no other: a name that reaches the browser is one the page's module holds already.

## What Changes

- A value held as an `object`, a `ValueType`, an `Enum`, one of .NET's interfaces for any value (`IComparable`, `IFormattable`, `IEquatable<T>`…) or
  a type parameter of a generic component crosses with its type beside it, and is in the browser what boxing it there makes: its text, a type
  test, `Equals` and a cast answer as in .NET. A text, a bool, a number a JSON number holds and a null say what they are, and cross bare.
- What holds other values, a list, a tuple, a pair, an anonymous object, says what each of them is, and the text .NET writes for it.
- What a visitor typed is never read as such a mark: any object or array in such a place is inside one, whatever its own members are called.
- **BREAKING** A value of a type the browser could not tell, which no code of the page names, stays on the server: the member is left out of the
  page, or the action fails, and the log names the component, the member and the type. It crossed as data with no type, and a cast, a
  type test and its text answered wrong.
- **BREAKING** A stream, a function or a type marked `[ServerOnly]` the component puts in such a member fails the build (EQ2027).

## Impact

- eqc: `HeldTypes` (what a component's code names), `HydrationSpec` (a held position), `HeldObjects` (EQ2027), and `held-types.json`, which it
  writes beside the bundle.
- The server: `HeldValueConverter` and `HeldTypes`, over `TwinWire`, which a page's state, an action's answer and a topic's payload are written by.
- The runtime: `utils/held-value.ts`, and `$eq.heldTypes`, which a page's module calls with the types it builds.
- `ActionTypes.Values` is the one list of .NET's own values: an argument of a Server Action is checked by it, and a held value's name is written by it.
- What stays as it is: browser to server, where an `object` is no type an action takes (EQ2023); an int and a double held so, and a long and a
  ulong, which are one value each in the browser; the text of a list of a type of
  the app's that no code of the page names, which is `System.Collections.IEnumerable` there; the text of a `JsonElement` held so, which is JSON's.
- An app that reads the JSON itself finds `{ "$held": …, "value": … }` where such a member holds anything but a text, a bool, a number or a null.
