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
- An array's element, or a span's, read into a text is guarded whatever its type is annotated, where it is read and where it
  is handed on: a cast, an arm, a `foreach` over the array, a variable it was written to.
- A text is what it was DECLARED to be wherever something else can write it. C#'s flow analysis forgets nothing at a call, so
  `_log = "x"; Clear(); _log += "a"` wrote `nulla` with no warning in C#: a `string?` member is guarded unless nothing writes
  it again, and so is a variable a lambda or a local function shares that a null is written to.
- A readonly or init-only member is believed while the object it is read off is the same one: `_p.Nick` of a record is not,
  since `_p` can hold another record by then.
- A type's own conversion to a text is applied on its way into one, a struct's too, and a null of a nullable struct stays null.
- A member of a value written behind `?.` is written on a copy of the value its holder is given, as it is with no guard, and
  a path that starts at a dictionary's entry or at an indexer of the app's reads it through its own call.
- A target written behind `?.` is a node at each step of its path, and a tuple's element is one too, so what the path runs
  is run once.
- A target known to hold a text keeps `s += 'a'`.

What it does not change: a `string` that code with annotations on declares not null and leaves null anyway (`= null!`, a
struct's field nobody set) is still believed, as a `+` believes it, and so is an array's element handed on by a member declared
`string` or by a call, a LINQ lambda's parameter over an array among them.

## Impact

- `src/eQuantic.UI.Compiler/CodeGen/Strategies`: `StringConversion` and `TextNullness` (the rule),
  `AssignmentExpressionStrategy` (the plain target and the one behind `?.`), `ReadModifyWrite` and
  `TupleMemberAccessStrategy` (a target evaluated once), `ValueFlow` (the value added to an `object`, and a type's own
  conversion to a text), `ValueCopies` (a value written behind `?.`, and one its own conversion makes a text).
- `openspec/specs/transpiler-expressions`: one requirement.
