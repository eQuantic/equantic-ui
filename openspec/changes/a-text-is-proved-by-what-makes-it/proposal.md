# A text is proved by what makes it

Closes #2894, a bug under #3142's parts.

## Why

.NET adds nothing for a null and JavaScript adds the word `null`, so eqc writes `x ?? ''` where a `string` may be one. It believed C#'s types for the
rest, and they say a null can't be there where one is, with no warning from the compiler:

- `_first = parts[0]; _first += "a"` over a `new string[2]` wrote `nulla`, and so did a property and an indexer that hand an element on.
- `public string N = null!; N += "a"`, a `string` in an array of tuples, an array walked as an `IEnumerable<string>`, a lambda's parameter and an `out` a
  local function writes each wrote it too.
- A state a method replaced after the code asked it, `if (_state.Error is null) return ""; Load(); var s = _state; "E:" + s.Error`, wrote `E:null`.

Each was measured on .NET 10 and on the compiled JavaScript.

## What Changes

- A `string` is added to a text as it is only where the build proves it holds one, by what makes it. Everything else is read as itself or as the empty
  text. What the type is declared to be decides nothing.
- A `ToString` and a conversion to a `string` of the app's are asked the same way: by what their body answers.
- A read that the old rule guarded and the proof settles loses its guard.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-expressions`: which `string` is read as itself or as the empty text.

## Impact

eqc alone. An app writes nothing new. Its page modules carry `?? ''` at more of the texts they add, five characters each before compression. Over the SDK's
own components the wider rule for fields, properties and calls added 62 guards in 30 modules, and the served runtime's compressed size did not grow.
