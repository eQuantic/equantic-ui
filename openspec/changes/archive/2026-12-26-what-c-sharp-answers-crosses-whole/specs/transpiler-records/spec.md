# transpiler-records

## MODIFIED Requirements

### Requirement: A mutable struct and a value tuple are copied where C# copies them

A value tuple, and a struct of the compilation that is not readonly, SHALL behave as values: a write of
a member through one name, or a member of the value's own that writes its state, SHALL NOT show
through any other name the value was assigned, passed, returned or boxed to. The twin SHALL copy on
write: before such a write, the variable, parameter, field or array element that holds the value is
given a copy of it, each value along the path first. `this` SHALL be copied where it leaves its struct's
member for a variable, an argument, a return or a boxing, and a mutating call on a property's or a
call's result SHALL run on a copy. A capture SHALL read the variable, as a C# closure does. A write
through a readonly field outside its constructor, an `in` or `ref` parameter, or a path whose evaluation
has effects is done in place.

A member that writes the value's own state is a method, a property's getter, an accessor of an indexer or an accessor of an
event. Run on a value C# only reads where it stands, it SHALL run on a copy each time and leave that value as it was: a
readonly field outside its constructor, an `in` or `ref readonly` parameter, the value a `?.` over a nullable found, a field
of a value inside one of these or inside a `foreach` or a `using` variable, and, in a readonly member of a struct, a field of
`this`. A field of an object one of these holds is that object's, and is written. Run on a `foreach` or a `using` variable
itself, it SHALL write that variable, as C# does, and leave what the variable was given from as it was.

A pattern-matching operation that runs such a member, a getter a property pattern reads or the `Deconstruct` a positional one
calls, SHALL run it on a copy of each value of the type its patterns reach, one for the whole operation, which every pattern
and every binding of it reads, and SHALL leave what the value was reached through as it was. A local or a parameter by value
that an `is` tests by name, or a `switch` expression whose guards are constants, SHALL be written by it, as the C# compiler
does, and no other name of its value SHALL be. The receiver of an extension block is one of those parameters, and so is a
primary constructor's that no member keeps, in an initializer or a base's argument. One the instance keeps is tested as a
copy, and so is `this`. A value matched as an interface or an `object` is a box, one for the whole operation, and what its
members write SHALL stay in it. A value handed by value to a body that is generic over its type and constrained to an
interface SHALL be a copy, as a `T`, a `T?`, one of the values a call lists for its `params` or the receiver of a member of
an extension block, and so SHALL a nullable one that is handed as it is. An expression that itself
writes a value, a call of a member that does or an assignment, SHALL give each value it writes its own copy first, whoever
takes what it answers: a pattern, such a body, or a variable that keeps it.

#### Scenario: A pattern over what a writing method answers

- **WHEN** `var other = holder.Own; holder.Own.Grown() is (13, 14)` runs, where `Grown()` adds 10 to its struct and answers a
  new one
- **THEN** `other` keeps its value, `holder.Own` holds 11 where it held 1, and the pattern asks the value `Grown()` answered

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

#### Scenario: A getter that writes its struct

- **WHEN** `var b = a; var n = b.Next;` runs over `public int Next { get { Value++; return Value; } }` and an `a.Value` of 1
- **THEN** `a.Value` is 1, `b.Value` 2 and `n` 2, as in .NET, where the browser changed `a` too

#### Scenario: An indexer's accessor and an event's

- **WHEN** `var b = a;` is followed by `b[2]` over an indexer whose getter counts its reads, by `b[2] = 5`, or by
  `b.Rung += Answer`
- **THEN** `a` keeps what it held

#### Scenario: A loop's variable that its own method writes

- **WHEN** `foreach (var one in cells) { one.Up(); text += one.Up(); }` runs, `Up` being `int Up() => ++Value;` and each
  `Value` being 1
- **THEN** each second call answers 3 and every element of `cells` still holds 1, as in .NET, where the browser answered 2

#### Scenario: A nullable's value

- **WHEN** `maybe?.Up()` runs twice over a `Cell?` whose `Value` is 1
- **THEN** both answer 2 and `maybe` still holds 1, as in .NET

#### Scenario: A pattern that reaches a value

- **WHEN** `holder is { Own: { Next: 2, Again: 3 } }` runs over an `Own.Value` of 1 and two getters that each add 1 to `Value`
- **THEN** it is true and `holder.Own.Value` is still 1, as in .NET, where the browser left 3 there

#### Scenario: A pattern that tests a local

- **WHEN** `var o = c; var found = c is (3, 4);` runs over a `c.Value` of 1 and a `Deconstruct` that adds 2 to `Value` and answers
  it and the next number
- **THEN** `found` is true, `c.Value` is 3 and `o.Value` is still 1, as in .NET

#### Scenario: A pattern over this, and over a parameter

- **WHEN** `public bool Look() => this is { Next: 2 };` runs over a `Value` of 1, and `class Spent(Cell cell) { public int Seen =
  cell is (3, 4) ? cell.Value : 0; }` is made from a cell whose `Value` is 1
- **THEN** `Look` answers true each time and `Value` is still 1, `Seen` is 3, and the caller's cell still holds 1, as in .NET

#### Scenario: A pattern that reads a value through its interface

- **WHEN** `cell is ICounted { Next: 2 } and Cell { Value: 1 }` runs over a `Value` of 1 and a getter that adds 1
- **THEN** it is false, since both patterns read one box, and `cell.Value` is still 1, as in .NET

## ADDED Requirements

### Requirement: A struct's method and its variable's name write one value

A member of a struct that runs on a static, a field of an object or an element of an array, or on a value one of them holds,
runs on that variable. What the member writes by the variable's own name SHALL be written to its `this`, and what it writes
to `this` SHALL be read by the name: an assignment of a member or of the whole value, a compound, a step, a deconstruction,
an `out`, a `ref` and a write behind `?.` alike. Where the name is another variable's, or the member runs on another value of
that type, each SHALL keep its own. What the member reads by the name and keeps SHALL be a copy, and so SHALL the old value a
step answers and what an assignment by the name answers, taken before a conversion of the type's own runs on it. What code
outside the member reads of a variable that a member of the type writes by its name, and keeps, stores or answers, SHALL be a
copy too: in an initializer, by the name a pattern gives it, as an operand an operator may answer, and as what a body generic
over the type answers of its own storage. A variable no member names SHALL be read with no copy, and a place that holds no
value yet SHALL be read as that. A member that writes only by the name writes its value, one marked `readonly` included, so
every other name of the value keeps what it held.

A local function every call of which runs before the member is done is part of it. One handed on, called by a lambda, or that
awaits writes the variable as any other code does. What code outside the struct, or a static member of it, writes to that
variable while the member runs is not covered.

#### Scenario: A static written while its method runs

- **WHEN** `public void Shared() { Value++; Holder.At.Value += 10; Value++; }` runs as `Holder.At.Shared()` over a `Value` of 1
- **THEN** `Holder.At.Value` is 13, as in .NET, where the browser answered 12

#### Scenario: What an assignment by the name answers, through the type's own conversion

- **WHEN** `public double Save(Deg next) { return Last = next; }` runs over a struct with an implicit conversion to `double`
- **THEN** it answers the number `next` converts to, where taking the copy after the conversion threw

#### Scenario: What another method answers of the variable meanwhile

- **WHEN** a method runs `Holder.At = next; var kept = Holder.Current(); Value++;` on `Holder.At`, and `Current()` answers
  `Holder.At`
- **THEN** `kept` holds what `next` held, and `Holder.At` one more

#### Scenario: What a class made meanwhile keeps

- **WHEN** a method runs `Holder.At = next; var kept = new Snapshot(); Value++;` on `Holder.At`, over
  `class Snapshot { public Cell Kept = Holder.At; }`
- **THEN** `kept.Kept` holds what `next` held

#### Scenario: A container that was given none

- **WHEN** `bool TryGet(out Vec found) { found = Slot.Value; return Slot.Has; }` reads a `Slot<Vec>` whose `T Value = default!`
  nobody assigned, and a member of `Vec` writes `Slot<Vec>.Value` by name
- **THEN** it answers false, and nothing throws

#### Scenario: Another value of the type

- **WHEN** the same method runs on a local whose `Value` is 100
- **THEN** the local holds 102 and `Holder.At.Value` is 11

#### Scenario: The whole value

- **WHEN** a method runs `Value++; Holder.At = new Cell { Value = 50 }; Value++;` on `Holder.At`
- **THEN** `Holder.At.Value` is 51

#### Scenario: An element of an array, of a rectangular one too

- **WHEN** `cells[1].Element(cells, 1)` and `grid[1, 0].Cross(grid, 1, 0)` each run `Value++`, add 10 to the element by its
  indexes and run `Value++` again, over a `Value` of 1
- **THEN** each element holds 13, and called with another index each element keeps its own writes

#### Scenario: A local function that runs later

- **WHEN** a method runs `Value++; void Add() { Holder.At.Value += 10; } Holder.Then = () => Add(); Value++;` on `Holder.At`,
  `var kept = Holder.At;` follows, and `Holder.Then()` runs
- **THEN** `kept.Value` is 3 and `Holder.At.Value` 13, as in .NET
