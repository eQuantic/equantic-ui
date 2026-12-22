# Proposal

Closes #2652, #2653 and #408, three Bugs, the first two found while the cases of #2561 were run on main's transpiler.

## Why

Three spellings of C# gave the browser a value .NET does not have, and the build said nothing.

- **`Cell c; c.Value = 3;`** (#2652). A local declared with no value was written `null`. A mutable struct and a tuple are
  copied before their first write, and there was nothing to copy: the module threw. An `out` parameter of such a type,
  filled a member at a time inside its method, held nothing and threw the same way.
- **`(cell, cell.Value) = (put.At, 5)`** (#2653). A deconstruction evaluates its targets' own expressions first, and the
  value `cell` held was taken as one of them, where a member of a value is a piece of the variable. The second write went
  to a value `cell` no longer held, and was lost. The copy a write takes was taken before the values were read, so
  `(a.X, b) = (5, a)` handed `b` the very value that is written next.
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
- A `ref` parameter nothing hands back, a constructor's or the receiver of an extension over `ref`, is written in the
  caller's own value: what a deconstruction gives it, a member or the whole, and what a method it is handed on to answers.
  What the body gives away of it is a copy. `this` as a target or an `out`, which gave a module that does not load, is
  written the same way.
- A field named through `base` is written on this object, whose field it is.
- `GetValueOrDefault()` with no argument asks `DefaultValue.Of`. A type parameter's stays null.

No public surface moves.

## Capabilities

### Modified Capabilities

- `transpiler-records`: a value declared with no value, and a deconstruction's target inside a value.
- `transpiler-expressions`: an empty nullable's default.
