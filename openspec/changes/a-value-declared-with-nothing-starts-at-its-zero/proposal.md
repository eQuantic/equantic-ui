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
- **`new Stepper(ref at, 4)`** and **`cell.Add(4)`** over `this ref Cell c` (#2653, found by its review). A method hands its
  `ref` back with its answer. A constructor answers the object it made, and an extension's receiver is no argument, so
  neither was handed back: a number, a text and a whole struct were lost, and a member of a struct was written into the
  object every other name of the value held.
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
- A constructor's `ref` and `out` are a reference to the caller's variable, `{ get v() { return at; }, set v($v) { at = $v; } }`,
  and the parameter's name in the constructor stands for its `v`. One rule for every type, for `: this(…)`, `: base(…)` and a
  primary constructor's base clause, in place of a parameter written in the object the caller's variable happened to hold.
- A method's `ref` is a variable of its own in every body, and the receiver of an extension over `ref` is handed back with
  the others. A call through a delegate, an override or an interface takes what is handed back whatever names the body
  gives its parameters. A property of an extension block that writes its `ref` receiver is EQ2008.
- `this` as a target, an `out`, a `ref` or the target of the struct's own operator is written in place, and leaves the member
  as a copy wherever it is kept.
- A field, and a property its twin keeps, named through `base` are this object's.
- A chained constructor's body reads what its `: this(…)` left in a parameter, and a local a switch's section declares is one
  variable for every section. Both were found while the rows above were written, and each threw or answered the old value.
- `GetValueOrDefault()` with no argument asks `DefaultValue.Of`. A type parameter's stays null.

No public surface moves.

## Capabilities

### Modified Capabilities

- `transpiler-records`: a value declared with no value, a deconstruction's target inside a value, and what a call, a
  constructor's included, is handed by reference.
- `transpiler-expressions`: an empty nullable's default.
