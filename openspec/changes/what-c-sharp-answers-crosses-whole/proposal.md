# What C# answers crosses whole

## Why

Four shapes of ordinary C# answered another value in the browser, or threw there, with a green build.

- A struct's getter, indexer or event accessor that writes its struct changed the value it was copied from: `var b = a; b.Next;`
  changed `a` (#2963). The copy was taken before a method that writes, and before nothing else.
- A struct's method that writes its own variable by the variable's name lost one of the two writes: 13 in .NET, 12 in the
  browser (#2962). The write by the name gave the variable a copy, and the method went on writing the old object.
- `Sum` with a selector that declares a variable threw (#2959): the inline sum had nowhere to declare it.
- A component's partial method was in no twin when its defining half came first, so the page called a method that was not
  there (#2969).

## What Changes

- Whatever a struct declares that writes the struct is one kind of member: a method, a getter, an indexer's accessor, an
  event's. The value is copied before one runs, and where C# runs a method on a defensive copy it runs any of them on one.
- A `foreach` or a `using` variable is written by its own member, as C# writes it, and the twin declares it as a variable
  where one does. A value found through `?.` over a nullable, and one a pattern reads, is a copy.
- A struct's member asks, when it runs, whether the static, the field or the element it names holds the very object it runs
  on, and writes it in place where it does.
- A selector of `Sum` that declares a variable is a function of its own.
- The defining half of a partial method or constructor is written by no emitter, and a call of a partial method nobody
  implements is dropped, as C# drops it.

## Impact

- Affected specs: `transpiler-records`, `transpiler-classes`, `transpiler-sequences`.
- Affected code: `ValueCopies`, `HeldValues`, `Place`, `ReadModifyWrite`, `OutArgument`, `ElementAccessStrategy`,
  `ForEachStatementStrategy`, `UsingLowering`, `PartialMemberExtensions`, `OmittedCallExtensions`, `ComponentParser`, `SumStrategy`.
- The question is written only in a member of a struct that writes its value and names a variable of its own type.
- Not covered: what code outside the struct writes to the variable while the struct's method runs, and a value inside another
  that the method replaces whole.
- The served runtime does not change.
