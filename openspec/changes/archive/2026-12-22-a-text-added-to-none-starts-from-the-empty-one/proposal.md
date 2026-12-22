# Proposal

Closes #2665, a Bug under #2498.

## Why

`s += "a"` over a string that is null builds, and leaves `nulla` in the browser where .NET leaves `a`. `n += 1` over a null
text leaves the number 1, and the next `n += 2` the number 3 where .NET holds the text `12`. The value added is converted as
C# converts it on its way into a text; the target crossed as it was. Every target does it: a local, a field, a property, an
element of an array, of a list and of a dictionary, an indexer's, a `ref` parameter, a member behind `?.`, and an `object` a
text is added to. Of the 32 uses the conformance class runs, 29 answered otherwise than .NET on main.

An array's element was wrong when it was read as well. `new string[2]` holds two nulls whatever its element's type is
annotated, and the read trusted the annotation: `texts[0] + "a"` wrote `nulla` in code with nullable annotations on.

## Prior art

- **Flutter.** Dart's `String?` has no `+`, so the null is refused when the code is compiled. C# defines the answer, so a
  refusal would turn away code that is right.
- **Blazor.** It runs .NET itself, so the null adds nothing.
- **.NET MAUI.** The same.
- **H5**, the C# to JavaScript compiler closest to this one, writes `System.String.concat(s, "a")` for both the `+` and the
  `+=`, a call for every concatenation.

What this does differently: the target is written from the empty text, `s = (s ?? '') + 'a'`, only where it may hold none,
by the rule a `+` already follows, so a loop that builds a text it started keeps JavaScript's own `+=`.

## What Changes

- A `+=` of text over a target that may be null writes `target = (target ?? '') + value`, the target's receiver and its
  index evaluated once. One over an `object` writes what the object holds as its text, as `o + "a"` does.
- An array's element read into a text is guarded whatever its type is annotated.
- A target known to hold a text keeps `s += 'a'`.

What it does not change: a `string` that code with annotations on declares not null and leaves null anyway (`= null!`, a
struct's field nobody set) is still believed, as a `+` believes it.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen/Strategies`: `StringConversion` (the rule), `AssignmentExpressionStrategy` (the plain
  target and the one behind `?.`), `ValueFlow` (the value added to an `object`).
- `openspec/specs/transpiler-expressions`: one requirement.
