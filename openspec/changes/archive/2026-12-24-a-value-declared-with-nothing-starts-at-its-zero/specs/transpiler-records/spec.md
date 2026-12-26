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

### Requirement: A struct's own value is written in place

`this`, which a member of a struct can assign, SHALL be written as a deconstruction's target, as an `out`, as a `ref` and by
an operator of the struct's own (`this += by`). Where the member gives it away, to a variable, an argument, a collection, a
delegate or a pattern's name, through a conditional or a switch expression included, it SHALL give a copy.

#### Scenario: A deconstruction's target

- **WHEN** a struct's method runs `(this, n) = (other, 1)`
- **THEN** the module loads, and the value the method was called on holds what `other` holds

#### Scenario: Swapped with another

- **WHEN** `public void Trade(ref Turn other) => Refs.Swap(ref this, ref other);` runs as `a.Trade(ref b)`
- **THEN** `a` holds what `b` held and `b` what `a` held, though a body generic over the type cannot copy what it keeps

#### Scenario: Kept by the method it is handed to

- **WHEN** a struct's method runs `Hold(ref this); Value = 90;` and `Hold` keeps its `ref Cell c` in a static
- **THEN** the static keeps the value from before the 90

### Requirement: A property the base keeps is read and written through base

An auto-property of the base's that no override can reach, read or written as `base.Level`, SHALL be this object's own, as a
field named through `base` is.

#### Scenario: Read and written

- **WHEN** a derived type runs `var before = base.Level; base.Level = 5;` over a `Level` that starts at 4
- **THEN** `before` is 4 and `Level` is 5, where the browser read `undefined`

### Requirement: A local a switch's section declares belongs to the switch

A local a section of a `switch` declares, by a declaration or by a deconstruction, SHALL be one variable for every section of
it, as C# scopes it: another section may assign it and read it, and so may a local function a section declares, which every
section may call. A constant a section declares SHALL be read by every section.

#### Scenario: Assigned by another section

- **WHEN** `switch (n) { case 1: int c = 1; return c; case 2: c = 5; return c; default: return 0; }` runs with `n` at 2
- **THEN** it answers 5, where the browser threw

#### Scenario: Two variables a deconstruction declares

- **WHEN** `switch (n) { case 1: var (a, b) = (3, 4); return a * 10 + b; case 2: a = 5; b = 6; return a * 10 + b; default: return 0; }`
  runs with `n` at 2
- **THEN** it answers 56

### Requirement: A chained constructor and its body have one variable

A parameter of a constructor its `: this(…)` writes, or holds in a lambda, and a variable the chain declares SHALL be the
variables the constructor's own body reads and writes.

#### Scenario: A value's parameter handed to another constructor of the type

- **WHEN** `public Rooted(Cell c) : this(ref c, 5) { Seen = Seen * 10 + c.Value; }` runs over a constructor that writes
  `c.Value = to` and sets `Seen` to it
- **THEN** `Seen` is 55, and the variable the caller passed by value keeps its own

#### Scenario: A lambda of the chain

- **WHEN** `public Held(int n) : this(() => n, n++) { n = 9; Seen = Seen * 10 + Read(); }` runs over 1, the constructor it
  chains to keeping the lambda in `Read` and 1 in `Seen`
- **THEN** `Seen` is 19, where the browser answered 12

#### Scenario: A variable the chain declares

- **WHEN** `public Outs(string text) : this(out var q, 5) { Seen += q; }` runs over a constructor that writes 5 to its `out`
  and 100 to `Seen`
- **THEN** `Seen` ends in 105, where the browser threw

## MODIFIED Requirements

### Requirement: A mutable struct and a value tuple are copied where C# copies them

A value tuple, and a struct of the compilation that is not readonly, SHALL behave as values: a write of
a member through one name, or a call of a method that writes the value's own state, SHALL NOT show
through any other name the value was assigned, passed, returned or boxed to. The twin SHALL copy on
write: before such a write, the variable, parameter, field or array element that holds the value is
given a copy of it, each value along the path first. `this` SHALL be copied where it leaves its struct's
member for a variable, an argument, a return or a boxing, and a mutating call on a property's or a
call's result SHALL run on a copy. A capture SHALL read the variable, as a C# closure does. A write
through a readonly field outside its constructor, a `foreach` or `using` variable, an `in` or `ref`
parameter, or a path whose evaluation has effects is done in place.

A method that writes the value's own state, called on a value C# only reads where it stands, SHALL run on a copy each time
and leave that value as it was: a readonly field outside its constructor, a `using` variable, an `in` or `ref readonly`
parameter, a field of a value inside one of these or inside a `foreach` variable, and, in a readonly member of a struct, a
field of `this`. A field of an object one of these holds is that object's, and is written.

#### Scenario: A tuple and a struct assigned to another variable

- **WHEN** `var u = t; t.Item1 = 9;` over `var t = (1, 2);`, and `var b = a; a.X = 9;` over a mutable struct
- **THEN** `u.Item1` stays `1` and `b.X` keeps its value, as in .NET

#### Scenario: An argument and a mutating method

- **WHEN** a method writes a field of the struct it is passed, and `c.Move(4)` writes `c` after `var d = c;`
- **THEN** the caller's struct keeps its value, and `d` keeps the value `c` had

#### Scenario: A value inside a value, an array element and a class's field

- **WHEN** `l.A.X = 5` after `var m = l;`, `arr[0].X = 7` after `var p = arr[0];`, and `h.P.X = 3` after `var q = h.P;`
- **THEN** `m.A.X`, `p.X` and `q.X` keep their values, as in .NET

#### Scenario: this leaving its member

- **WHEN** `public int Snap() { var copy = this; V = 5; return copy.V; }` runs on a value whose `V` is `1`
- **THEN** it answers `1`, and the value holds `5`

#### Scenario: A method that writes a value inside one that is only read

- **WHEN** `line.A.Up()` runs twice over `foreach (var line in all)`, or over a readonly field `line`, `Up` being
  `int Up() => ++V;` and `A.V` being 1
- **THEN** both calls answer 2 and `A.V` is still 1, as in .NET; the browser answered 2 and 3

#### Scenario: A method that writes a field of this, in a readonly member

- **WHEN** `readonly int Peeked() => A.Up() + A.V;` runs over an `A.V` of 1
- **THEN** it answers 3 and `A.V` is still 1, as in .NET

### Requirement: A record's and a struct's members lower as a class's do

A record's and a struct's method, operator, conversion and computed property SHALL be lowered
through the same lowering as a class's members, their own and a default an interface supplies: an
async method SHALL run as an async function, an iterator SHALL return its sequence, an `out` or
`ref` parameter SHALL be the caller's variable, and a variable an expression body's pattern binds SHALL
be declared before its use. A parameter SHALL be declared by the name every reference to it uses.
Whether a method is async SHALL be decided by its `async` modifier or its return type's symbol, never
by the type's name, and a getter that yields SHALL return its sequence.

#### Scenario: An async method and an iterator

- **WHEN** `record R(int V)` declares `async Task<int> Own() => await Task.FromResult(V);` and
  `IEnumerable<int> Mine() { yield return V; yield return V + 1; }`
- **THEN** `await new R(3).Own()` answers 3 and `string.Join(",", new R(3).Mine())` answers `3,4`, as in .NET

#### Scenario: A pattern variable in an expression body

- **WHEN** `struct SE` declares `public override bool Equals(object o) => o is SE m && m.V == V;`
- **THEN** `new SE(1).Equals(new SE(1))` answers true, and `List<SE>.Remove(new SE(1))` removes it

#### Scenario: A return type named like a task

- **WHEN** `record R(int V)` declares `TaskItem First() => new TaskItem(V);` with `record TaskItem(int N)`
- **THEN** `new R(4).First().N` answers 4, the method not being async

#### Scenario: A reserved parameter name

- **WHEN** a record's method takes `int package` or `int @class`
- **THEN** it runs, the parameter declared as `package$` or `class$`, the name every use of it has
