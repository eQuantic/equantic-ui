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

### Requirement: A constructor's ref and out are the caller's variable

A constructor answers the object it made, so nothing it is given by reference can be handed back with it. A `ref` and an
`out` parameter of a constructor, of any type, SHALL be the caller's variable: what the constructor writes, a member or the
whole, SHALL be in that variable at once, and what it reads SHALL be what the variable holds then. The receiver and the
index the variable is reached through SHALL be evaluated once, before the call. No other name that held the variable's value
SHALL change. A constructor that hands the parameter on, to its base's, to another of its type or to a method, SHALL hand on
the same variable. An `out` of a mutable struct or of a tuple SHALL start as its type's zero whatever the variable held. A
`ref readonly` parameter is only read, and SHALL take the value. A struct that hands a constructor `ref this` SHALL be a
build error, since `this` is no variable the browser can give another value.

#### Scenario: A number and a text

- **WHEN** `public Stepper(ref int n, int by) { n += by; n++; }` runs as `new Stepper(ref at, 4)` over an `at` of 1
- **THEN** `at` is 6, as in .NET, where the browser left it at 1

#### Scenario: A member written, with another name that held the value

- **WHEN** `var old = cell; new Filler(ref cell);` runs a constructor that writes `c.Value = 5` over a `cell` whose `Value`
  is 1
- **THEN** `cell.Value` is 5 and `old.Value` is 1

#### Scenario: The whole and then a member of it

- **WHEN** a constructor runs `(c, c.Value) = (put.At, 5)` over its `ref Cell c` and a `put.At` whose `Value` is 1
- **THEN** the caller's `Value` is 5 and `put.At.Value` is 1

#### Scenario: Handed on

- **WHEN** a constructor hands its `ref Cell c` on to a method that swaps two of them, and another hands its own to its
  base's constructor, which writes `c.Value = 5`
- **THEN** the callers' variables hold what the method and the base's constructor wrote

#### Scenario: One variable by two names

- **WHEN** `public Mirror(ref int a, ref int b) { a = 3; b += 1; }` runs as `new Mirror(ref at, ref at)`
- **THEN** `at` is 4

#### Scenario: A value's parameter handed to another constructor of the type

- **WHEN** `public Rooted(Cell c) : this(ref c, 5) { Seen = Seen * 10 + c.Value; }` runs over a constructor that writes
  `c.Value = to` and sets `Seen` to it
- **THEN** `Seen` is 55, and the variable the caller passed by value keeps its own

### Requirement: What a method is handed by ref is a variable of its own, handed back

A `ref` parameter of a method, a local function or a lambda, and the receiver of an extension over `ref`, a classic one's or
an extension block's, SHALL be a variable of the body's own, which holds the caller's value and is handed back when the body
ends. Writing it, a member or the whole, SHALL change no other name that holds the value. A receiver's place SHALL be
evaluated once, before the call's arguments. A call SHALL take what is handed back whatever names the body gives its
parameters, through a delegate, an override or an interface, and an override that gives one such parameter the name its base
gives another SHALL be a build error. An extension property or indexer whose getter writes its `ref`
receiver SHALL be a build error, since it answers its value alone.

#### Scenario: Another name that holds the value

- **WHEN** `var old = cell; Refs.Bump(ref cell);` runs a method that adds 5 to `c.Value`, over a `cell` whose `Value` is 1
- **THEN** `cell.Value` is 6 and `old.Value` is 1

#### Scenario: The receiver of an extension

- **WHEN** `var cell = put.At; cell.Add(4);` runs `static void Add(this ref Cell c, int by) { c.Value += by; }`, and
  `cells[i++].Add(4)` runs over an array's element
- **THEN** `cell` and the element hold 5, `put.At.Value` is 1, and `i` stepped once

#### Scenario: A number's

- **WHEN** `var before = n.Step();` runs `static int Step(this ref int n) => n++;` over an `n` of 1
- **THEN** `before` is 1 and `n` is 2, where the browser left `n` at 1

#### Scenario: Parameters named otherwise

- **WHEN** `delegate void Handed(ref Cell cell, out int before)` holds the lambda `(ref Cell x, out int seen) => …`, and an
  interface's `Move(ref Cell c, out int n)` is answered by `Move(ref Cell cell, out int seen)`
- **THEN** both calls fill the caller's two variables

### Requirement: A struct's own value is written in place

`this`, which a member of a struct can assign, SHALL be written as a deconstruction's target, as an `out`, as a `ref` and by
an operator of the struct's own (`this += by`). Where the member gives it away, to a variable, an argument, a collection, a
delegate or a pattern's name, through a conditional or a switch expression included, it SHALL give a copy.

#### Scenario: A deconstruction's target

- **WHEN** a struct's method runs `(this, n) = (other, 1)`
- **THEN** the module loads, and the value the method was called on holds what `other` holds

#### Scenario: Swapped with another

- **WHEN** `public void Trade(ref Turn other) => Refs.Swap(ref this, ref other);` runs as `a.Trade(ref b)`
- **THEN** `a` holds what `b` held and `b` what `a` held

### Requirement: A property the base keeps is read and written through base

An auto-property of the base's that no override can reach, read or written as `base.Level`, SHALL be this object's own, as a
field named through `base` is.

#### Scenario: Read and written

- **WHEN** a derived type runs `var before = base.Level; base.Level = 5;` over a `Level` that starts at 4
- **THEN** `before` is 4 and `Level` is 5, where the browser read `undefined`

### Requirement: A local a switch's section declares belongs to the switch

A local a section of a `switch` declares SHALL be one variable for every section of it, as C# scopes it: another section may
assign it and read it.

#### Scenario: Assigned by another section

- **WHEN** `switch (n) { case 1: int c = 1; return c; case 2: c = 5; return c; default: return 0; }` runs with `n` at 2
- **THEN** it answers 5, where the browser threw
