# What C# answers crosses whole

## Why

Four shapes of ordinary C# answered another value in the browser, or threw there, with a green build.

- A pattern that runs a getter or a `Deconstruct` that writes its struct changed the value it reached: `holder is { Own: { Next:
  2 } }` left `holder.Own` changed, and so did a body generic over the struct's type that reads such a getter off its parameter
  (#2963). The rest of that issue, `var b = a; b.Next;` changing `a`, is on `main` since #3017.
- A struct's method that writes its own variable by the variable's name lost one of the two writes: 13 in .NET, 12 in the
  browser (#2962). The write by the name gave the variable a copy, and the method went on writing the old object.
- `Sum` with a selector that declares a variable threw (#2959): the inline sum had nowhere to declare it.
- A component's partial method was in no twin when its defining half came first, so the page called a method that was not
  there (#2969).

## What Changes

- A pattern-matching operation takes one copy of each value its patterns reach, where one of them runs a member that writes a
  value of the type, and every pattern and binding of the operation reads that copy. A local or a parameter it tests by name is
  given its own copy first and is then written, which is what the C# compiler does.
- A value handed by value to a body generic over its type and constrained to an interface is a copy.
- A struct's member asks, when it runs, whether the static, the field or the element it names holds the very object it runs
  on, and writes it in place where it does.
- A selector of `Sum` that declares a variable is a function of its own.
- The defining half of a partial method or constructor is written by no emitter, and a call of a partial method nobody
  implements is dropped, as C# drops it.

## Impact

- Affected specs: `transpiler-records`, `transpiler-classes`, `transpiler-sequences`.
- Affected code: `ValueCopies`, `HeldValues`, `Place`, `OutArgument`, `PatternConverter`, `MatchParts`, `PartialMemberExtensions`,
  `OmittedCallExtensions`, `ComponentParser`, `TwinConstructor`, `SumStrategy`.
- The question is written only in a member of a struct that writes its value and names a variable of its own type.
- Not covered: what code outside the struct writes to the variable while the struct's method runs; a value inside another that
  the method replaces whole; and a local a tuple literal lists, `(cell, 2) is ((3, 4), 2)`, which C# tests where it is and the
  browser copies. A `switch` statement over a local copies it here, as a Debug build of C# does and a Release one does not.
- The served runtime does not change.
