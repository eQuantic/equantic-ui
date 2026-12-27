# A pattern reads each part once

## Why

Two shapes of ordinary C# answered another value in the browser, with a green build.

- A list pattern was asked of a JavaScript array alone (#3062). `rack is [1, .., 3]` over a class that counts and has an
  indexer was False whatever it held, and so was one over an `IList<int>` that held such a class, over a string, and over a
  `byte[]`.
- A part of the value was read again at each test (#3063). In
  `gate switch { { State: 1 } when gate.Move() => 10, { State: 1 } => 20, _ => 30 }`, where `Move` writes `State` and answers
  false, .NET answers 20 and the browser answered 30: the second arm tested what the guard had written.

Measuring them against .NET found two more, with no issue of their own:

- The pattern after a `..` was asked nothing: `new[] { 1, 2, 3, 4 } is [1, .. [3, 3], 4]` was True.
- `p is var (a, b)` matched and gave its names nothing.

## What Changes

- A list pattern reads the count and the elements of the value through the members C# binds, as an access of the value
  does: an array, a list and a string are subscripted, a class of the app's is asked by its count and its indexer, and an
  interface by the runtime. What a `..` leaves is a value the pattern after it is asked of.
- A pattern-matching operation reads each part once, and every later test and binding has what that read answered: an element, a count, a slice, and, where
  something the operation runs may write, a field, an automatic property and a struct too.
- What may write is asked of the C#: a guard with a pattern after it, or a member a pattern reads. It is a list of what is
  known to write nothing, and all else may write. An operation that writes nothing is written as it was.
- Where a member a pattern reads may write, a part a pattern only names is read where it stands, and not after the tests.
- A record's own `Deconstruct` reads each of its properties once, whichever the pattern asks, where that can be told.
- `var (a, b)` is the pattern it is short for, `(var a, var b)`.

## Impact

- Affected specs: `transpiler-expressions`.
- Affected code: `PatternConverter`, `MatchParts`, `Indexer`, and the new `ListParts`, `MatchEffects` and `Effects`.
- An element counted from the end of a type whose indexer takes a `System.Index`, and a slice kept of one whose indexer takes
  a `System.Range`, fail the build with EQ1004, as the access they stand for does. They were always False.
