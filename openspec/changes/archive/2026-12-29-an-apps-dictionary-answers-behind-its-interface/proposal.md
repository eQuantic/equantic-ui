## Why

A class of the app's own that implements `IReadOnlyDictionary<K, V>` threw in the browser, or answered `undefined`, at every member
but its loop (#3288). The build wrote each call through the interface as a call of JavaScript's `Map`, which the runtime's
dictionary class is and the app's class is not: `m["a"]` was `$eq.collections.mapGet(m, "a")` over an object with no `get`, `m.ContainsKey("a")` was `m.has("a")`, and
`m.Count` was `m.size`, which is undefined there.

`IDictionary<K, V>` had the same defect, and one more: a class that writes all of its members did not build. The interface has two
`Add` and two `Remove`, one over a key and one over a pair, and both landed on one name of the twin (EQ1007).

## What Changes

- Every member of `IReadOnlyDictionary` and `IDictionary` asks what the interface holds. An app's class answers by its own members,
  each called once and as .NET calls it, and a `Dictionary`, a `SortedDictionary` or a `SortedList` keeps its own way, asked once
  whether it is one of the app's.
- The extensions .NET writes over the two interfaces, `GetValueOrDefault`, `TryAdd` and `Remove(key, out value)`, ask an app's class
  as .NET's do: `TryGetValue`, or `ContainsKey` and `Add`.
- An interface of the app's that derives from one of the two, and a type parameter held to one, answer the same way.
- The `Add` and the `Remove` over a pair hold names of their own on the twin, so a class that implements `IDictionary` whole builds.
  One that answers another interface of the app's with either is refused (EQ1007), since a call through that one reaches the name
  that takes a key.

## Capabilities

### Modified Capabilities

- `runtime-dictionaries`: a new requirement for a dictionary read through its interface.
- `transpiler-interfaces`: a new requirement for the members over a pair.

## Prior art

- **Flutter**: Dart's `Map` is an interface, and `MapBase` is the class an app derives from to write its own. dart2js writes a call
  through `Map` as a call of the object's own member, `m.$index(0, "a")`, which its own maps and an app's both carry. This one asks
  the object which it is, since .NET's dictionary is a JavaScript `Map` here and holds its entries under that class's names.
- **Blazor** and **.NET MAUI**: .NET itself runs, and the call is the interface's.

## Impact

- `src/eQuantic.UI.Compiler`: `DictionaryFace` says which types may hold a dictionary of the app's own, and the strategies that read,
  write and look up ask it. `TwinMethodName` names the members over a pair.
- `src/eQuantic.UI.Runtime`: `dictionaryOf` in `utils/app-dictionary.ts`, which hands back .NET's as it is and wraps the app's.
