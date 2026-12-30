# A Guid keeps its type and its formats

Closes #3339 and #3382, bugs under #3142.

## Why

The browser holds a Guid as its canonical text, `0f8fad5b-d9cb-469f-a165-70867728950e`, and nothing there said it was more than a text:

- `id.ToString("N")` answered the hyphened text, and so did every other format, by an interpolation and by `string.Format` too: the
  formatter was handed a text, which takes no format, and gave it back (#3339).
- `object o = id;` made `o` a `string`: `o is string` answered true, `o.Equals(id.ToString())` too, `(string)o` gave the text where .NET
  throws, a dictionary of objects kept a Guid and its text under one key, and `string.Format("{0:N}", o)` kept the hyphens (#3382).

Each built with no word and answered another thing than on the server.

## What Changes

- A Guid boxed into an `object`, a `ValueType` or an interface keeps its type, as an enum's member, a float and a char do: the same box,
  with the same questions asked of it. `o is Guid`, `o as Guid?` and a `switch` arm over one are answered, where the build refused them.
- The box writes a Guid in the formats .NET has for one (`N`, `D`, `B`, `P`, `X`, in either case) and throws .NET's `FormatException` for
  any other. A Guid written in a format goes to the formatter in its box, so one place knows the letters.
- `id.CompareTo(o)` and `OfType<Guid>()` over objects build.
- A Guid that is never held as an object and never written in a format is written as it was.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `transpiler-bcl`: what a Guid writes in a format.
- `transpiler-expressions`: a Guid is one of the values that keep their type as an `object`.
- `transpiler-sequences`: `OfType` of a Guid.

## Impact

eqc and the served runtime. No public member moves. What an app sees change is what it was told wrong: a cast of such an object to
`string` throws now, as in .NET, and a dictionary of objects holds a Guid and its text apart.

A Guid that code which knows no type of it boxed, a type parameter's or the server's, is still its text, so a text written as .NET writes a
Guid passes a cast to one, where .NET refuses it. A char has the same limit.
