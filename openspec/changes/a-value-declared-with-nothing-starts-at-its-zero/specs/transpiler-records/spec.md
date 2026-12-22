# Spec delta

## ADDED Requirements

### Requirement: A value declared with no value is filled a member at a time

A local, a `for` loop's variable and an `out` parameter inside its method, of a value tuple or of a struct of the
compilation that is not readonly, declared with no value, SHALL start as their type's zero, so that C#'s member by member
assignment writes into a value. Each declaration a loop runs again SHALL start as a value of its own. A local of any other
type SHALL be written as before, since C# assigns it whole before it is read.

#### Scenario: A struct and a tuple filled a member at a time

- **WHEN** `Cell c; c.Value = 3;` and `(int A, string B) t; t.A = 1; t.B = "x";` run
- **THEN** `c.Value` is 3 and `t` is `(1, x)`, as in .NET, where the browser threw

#### Scenario: A value inside a value

- **WHEN** `Outer o; o.Inner.Value = 1;` runs
- **THEN** `o.Inner.Value` is 1

#### Scenario: An out parameter

- **WHEN** `void Make(out Point p) { p.X = 3; p.Y = 4; }` is called as `Make(out var made)`
- **THEN** `made` holds 3 and 4

### Requirement: A deconstruction's target inside a value is written where its variable stands

A deconstruction's target that names a member of a mutable struct or of a tuple SHALL be written in the variable, field or
array element that holds the value when that target is written, after the targets before it. The receiver and the index that
reach the variable SHALL be evaluated first, in the order the targets are written, and once each. The write SHALL change no
other name that holds the value, the source of the deconstruction and the value an earlier target took included.

#### Scenario: A member of a value an earlier target replaced

- **WHEN** `(cell, cell.Value) = (put.At, 5)` runs over a `put.At` whose `Value` is 1
- **THEN** `cell.Value` is 5 and `put.At.Value` is 1, as in .NET, where the browser left `cell.Value` at 1

#### Scenario: A tuple's element after the tuple

- **WHEN** `(t, t.A) = (other, 5)` runs over `other` of `(1, 2)`
- **THEN** `t` is `(5, 2)` and `other` is `(1, 2)`

#### Scenario: A value read before it is written

- **WHEN** `(a.X, b) = (5, a)` runs over an `a` whose `X` is 1
- **THEN** `b.X` is 1 and `a.X` is 5

#### Scenario: An index another target moves

- **WHEN** `(i, cells[i].Value) = (1, 5)` runs with `i` at 0
- **THEN** `cells[0].Value` is 5, since the element is reached before `i` is written

#### Scenario: An element counted from the end

- **WHEN** `(cells[^1], cells[^1].Value) = (put.At, 5)` runs over a `put.At` whose `Value` is 1, and so does
  `put.Deconstruct(out cells[^1], out cells[^1].Value)` over a record that holds the two
- **THEN** the element's `Value` is 5 and `put.At.Value` is 1

#### Scenario: A field of the base

- **WHEN** a derived type runs `(base.At.X, base.At.Y) = (3, 4)` over a field `At` its base declares
- **THEN** the module loads, and `At` holds 3 and 4, read as `At` or as `base.At`

### Requirement: What a deconstruction gives a ref parameter nothing hands back reaches the caller

A `ref` parameter of a constructor, whose caller receives the object it made, and the receiver of an extension over `ref`,
which is no argument of the call, are handed back by nothing. Where such a parameter is of a mutable struct or of a tuple, a
deconstruction, a record's own `Deconstruct` called by name and a call the parameter is handed on to SHALL write what they
give it, a member or the whole, into the value the caller's variable holds. A member written after the whole SHALL change
nothing of the value the whole was read from. What the body gives away of the parameter SHALL be a copy. `this`, which a
method of a struct can assign, SHALL be written the same way as a deconstruction's target and as an `out`.

#### Scenario: A member written in a constructor

- **WHEN** `public Filler(ref Cell c) { int n; (c.Value, n) = (5, 1); }` runs as `new Filler(ref cell)`
- **THEN** `cell.Value` is 5, as in .NET

#### Scenario: The whole and then a member of it

- **WHEN** a constructor runs `(c, c.Value) = (put.At, 5)` over its `ref Cell c` and a `put.At` whose `Value` is 1, and so does
  an extension over `this ref Cell c`
- **THEN** the caller's `Value` is 5 and `put.At.Value` is 1

#### Scenario: Handed on to a method

- **WHEN** a constructor hands its `ref Cell c` on to a method that writes `(x, x.Value) = (put.At, 5)` over its own
- **THEN** the caller's `Value` is 5 and `put.At.Value` is 1

#### Scenario: Two of them, each given the other's

- **WHEN** a constructor runs `(a, b) = (b, a)` over two `ref` parameters
- **THEN** the caller's two variables hold each other's value

#### Scenario: A struct's own value

- **WHEN** a struct's method runs `(this, n) = (other, 1)`
- **THEN** the module loads, and the value the method was called on holds what `other` holds
