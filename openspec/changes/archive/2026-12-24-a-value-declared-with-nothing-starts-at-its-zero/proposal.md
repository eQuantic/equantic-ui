# Proposal

Closes #2652, #2653 and #408, three Bugs, the first two found while the cases of #2561 were run on main's transpiler.

## Why

Four spellings of C# gave the browser a value .NET does not have, and the build said nothing.

- **`Cell c; c.Value = 3;`** (#2652). A local declared with no value was written `null`. A mutable struct and a tuple are
  copied before their first write, and there was nothing to copy: the module threw. An `out` parameter of such a type,
  filled a member at a time inside its method, held nothing and threw the same way.
- **`(cell, cell.Value) = (put.At, 5)`** (#2653). A deconstruction evaluates its targets' own expressions first, and the
  value `cell` held was taken as one of them, where a member of a value is a piece of the variable. The second write went
  to a value `cell` no longer held, and was lost. The copy a write takes was taken before the values were read, so
  `(a.X, b) = (5, a)` handed `b` the very value that is written next.
- **`new Stepper(ref at, 4)`** and **`cell.Add(4)`** over `this ref Cell c` (#2653, found by its review). A method took a
  `ref`'s value and handed it back with its answer. A constructor answers the object it made, and an extension's receiver
  is no argument, so neither was handed back: a number, a text and a whole struct were lost, and a member of a struct was
  written into the object every other name of the value held. And a value handed back at the end is no reference: one
  variable by two names (`Mirror(ref n, ref n)`), a static the body also reads by its own name, a body that throws after it
  wrote and an argument that calls again over the same variable each answered another value than .NET's.
- **`day.GetValueOrDefault()`** (#408). The call with no argument kept a table of defaults of its own, which knew the
  numbers, the bool and the enums, and answered `null` for a date, a `Guid`, a `char`, a struct and a tuple.

#408 lists three sites more. A plain class's properties (#654), a record parameter's `= default` (#409) and a skipped
parameter of a method read from metadata (#450) ask the one table already, or write the constant in its type. This change
takes the row that was left.

## What Changes

- A local, a `for` loop's variable and an `out` parameter of a mutable struct or of a tuple, declared with no value, start
  as their type's zero. A local of any other type is written as it was.
- A deconstruction's target inside a value captures what its variable reads (a receiver, an index) and writes the
  variable as it stands when the target is written. Each copy is taken at the write that needs it, and a value two targets
  write is copied once, unless a write between them can have replaced it.
- The copy asks only whether the storage can be replaced, since each part of the place is evaluated once by then, so an
  element counted from the end and a field of a call's answer get theirs, in a record's own `Deconstruct` too.
- Every `ref` and `out` parameter is a reference to the caller's variable, `{ get v() { return at; }, set v($v) { at = $v; } }`,
  and the parameter's name in the body stands for its `v`: a method's, a constructor's, a local function's, a lambda's, a
  delegate's and an extension's receiver over `ref`, of every type. One rule in place of two: the object a method handed its
  answer and its outs back in, `{ $: answer, name }`, is gone, and with it the function every such body ran in and the one
  every call was read through. C#'s own model of it, so what C# allows a reference works: two names for one variable, a
  body that throws, a call inside the arguments of another, a method group of a platform method with an `out`
  (`Reading read = int.TryParse`), a delegate built from another, an extension block's property that writes its receiver, and
  an `out` counted from the end after an argument that runs code. The last four were build errors.
- `this` as a target or the target of the struct's own operator is written in place, and leaves the member as a copy wherever
  it is kept. Handed by reference, it is the struct itself, written in place too.
- An `in` and a `ref readonly` parameter are the caller's variable too, a reference that only reads, and a value of their own
  where the argument names no variable (#2960). They were the value the variable held when the call was made. A constructor's,
  an operator's, a conversion's and an indexer's stay a value: the runtime builds a record from its values.
- A call that holds a value by two names, the struct its method runs on and `this` by reference, has
  one variable: the variable gets a copy of its own before the call, and while it still holds that object a write through the
  reference is made into it. Which variable is which is asked when the call runs, since `cells[i].Take(ref cells[j])` is one
  only where the indexes are. A value inside the variable handed, and one a body generic over its type under a constraint
  takes, stop the build (EQ2008).
- A field, and a property its twin keeps, named through `base` are this object's.
- A chained constructor's body has the variables its `: this(…)` writes, holds in a lambda or declares, and what a switch's
  section declares, a deconstruction's names, a constant and a local function included, is every section's. Both were found
  while the rows above were written, and each threw or answered the old value.
- `GetValueOrDefault()` with no argument asks `DefaultValue.Of`. A type parameter's stays null.

No public surface moves.

## Prior art

.NET passes the variable's address, and every read and write of the parameter goes through it. JavaScript has no address, so
a program that keeps the semantics boxes the variable's accessors. Blazor and MAUI run .NET's own, and Dart has no `ref` or
`out` to translate, so none of the three has an answer to compare: Dart's idiom, a record as the answer, is the shape this
change removes, since C# lets a body be observed before it ends.

## Capabilities

### Modified Capabilities

- `transpiler-expressions`: what a call hands by reference, a method group and a delegate built from another whose parameters
  are references, an `out` counted from the end after code, and an empty nullable's default.
- `transpiler-records`: a value declared with no value, a deconstruction's target inside a value, a struct's own value, what
  a switch's section declares and what a constructor's chain and its body share.
- `transpiler-interfaces`: an explicit implementation that hands an `out` or a `ref` on answers as the member it calls.
- `transpiler-statements`, `transpiler-expression-variables`, `transpiler-source-maps`: a local function's `out`, the type of
  an `out` parameter, and a body with one, which nothing wraps now.
