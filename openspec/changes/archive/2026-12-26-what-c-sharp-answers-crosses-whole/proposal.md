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
  given its own copy first and is then written, which is what the C# compiler does. `this`, and a primary constructor's
  parameter the instance keeps, are copied, and a value matched as an interface is one box.
- A value handed by value to a body generic over its type and constrained to an interface is a copy, as a `T`, a `T?`, one
  of the values a call lists for its `params` or an extension block's receiver.
- A struct's member asks, when it runs, whether the static, the field or the element it names holds the very object it runs
  on, and writes it in place where it does. Code outside the member that reads a variable a member names and keeps what it
  read keeps a copy, since the member goes on writing the one object. No other variable of the type is copied for it.
- A selector of `Sum` that declares a variable is a function of its own.
- The defining half of a partial method or constructor is written by no emitter, and a call of a partial method nobody
  implements is dropped, as C# drops it. A partial constructor takes the defaults its defining half states, as C# does, and
  whoever asks what a partial member does reads the half with the body: a subscription to a partial event runs the accessors
  it was given, where it wrote a field nothing reads, and an extension called on its receiver takes its definition's defaults.

## Impact

- Affected specs: `transpiler-records`, `transpiler-classes`, `transpiler-sequences`.
- Affected code: `ValueCopies`, `HeldValues`, `Place`, `OutArgument`, `PatternConverter`, `MatchParts`, `PartialMemberExtensions`,
  `OmittedCallExtensions`, `ParameterSymbolExtensions`, `EventAccessors`, `BoundArguments`, `SymbolSources`, `ComponentParser`,
  `TwinConstructor`, `SumStrategy`.
- The question is written only in a member of a struct that writes its value and names a variable of its own type.
- Not covered: what code outside the struct, or a static member of it, writes to the variable while the struct's method runs; a
  value inside another that the method replaces whole; and a local a tuple literal lists, `(cell, 2) is ((3, 4), 2)`, which C# tests where it is and the
  browser copies. A `switch` statement over a local copies it here, as a Debug build of C# does and a Release one does not.
- Not covered: a value a member keeps after it reached it through something that holds it (a `foreach`, a spread, a struct or a
  record that holds it and is copied whole), which goes on naming the object the member writes. Before this change that was so of a member that
  never writes its variable by name. One that does was right about what it kept and wrong about the variable, and is now
  right about the variable.
- Not covered either, and older than this change: a lambda that runs at once inside the member and writes, what a body generic
  over the struct's type does with a value it was handed (`ref`, a second variable, a field), and how many times and in which
  order a pattern reads a member and takes its bindings, which is #3063's.
- The served runtime does not change.
