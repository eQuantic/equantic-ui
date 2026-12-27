# A refused key is written as its type writes it

## Why

A dictionary refuses a key already there, and a read of one that is not, with .NET's exception and words (#440), and wrote the key
inside them with `String(key)`. An enum is held by its member's key and a tuple as an array, so `Key: DeepBlue` came out as
`Key: deepBlue` and `Key: (1, 2)` as `Key: 1,2`, and a number and a date were written without the culture in force (#3037).

## Prior art

- **.NET** writes the key by its own `ToString`, in the culture in force: `ThrowHelper.ThrowAddingDuplicateWithKeyArgumentException`
  formats the key as an `object`. The value knows its type there. Here a tuple is an array and an enum a string.
- **Blazor** and **.NET MAUI** run .NET itself, so the question does not come up. **Flutter**'s `Map` has no `add` that refuses.

## What Changes

- A dictionary is told, where it is built, how its key is written when only the key's type says it, and a `SortedDictionary` its
  value too, in the vocabulary the compiler already hands a tuple's, a record's and a pair's text. An integer, a string and
  every key whose value says its own text say nothing, so their construction is unchanged.
- One that crosses from the server is told the same by its hydration spec.
- `ToDictionary` adds through the dictionary's own `add`, which is now the one place that builds the message.

## Impact

- Spec: `runtime-dictionaries`, one requirement added.
- Code: `StringConversion.PairParts`, `DictionaryStrategy`, `LinqTableStrategy` and `HydrationSpec` in the compiler;
  `utils/dictionary.ts`, `sorted.ts`, `linq.ts`, `overflow.ts` and `hydrate.ts` in the runtime.
- An app that reads these messages reads .NET's text now. Nothing else it does changes.
