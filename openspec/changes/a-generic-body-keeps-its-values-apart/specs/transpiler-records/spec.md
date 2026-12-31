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
members write SHALL stay in it. An expression that itself
writes a value, a call of a member that does or an assignment, SHALL give each value it writes its own copy first, whoever
takes what it answers: a pattern, a generic body, or a variable that keeps it.

All of this SHALL hold inside a body generic over the value's type, which is written once for a struct and for a class. A member of the
interface a type parameter is held to writes the value where a mutable struct of the build, the app's or a project's it references,
answers it with a member that does, and the body SHALL then keep its names apart as any other body does, under a variable, a parameter, a
`T?`, a field, an element, a `using` and a loop's variable. A class, a record class and a readonly struct SHALL be shared there as they are
in .NET, and so SHALL a box be, where the type parameter is the interface itself: what one name writes there every other name reads. The
body SHALL do so by whichever way C# lets it write the value: a call, a setter, a compound assignment, a step, an event, and any of them
behind a `?.`; and a setter run on a value that is only read where it stands SHALL leave that value as it was. A value of a type parameter
converted to an `object` or to an interface SHALL be a box of its own, whatever the parameter is held to. A body whose type parameter no
struct of the build is written through SHALL be written with no copy, and who calls a generic body SHALL take none for it.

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

#### Scenario: A generic class that keeps its value under another name

- **WHEN** `var g = At; g.Dispose();` runs in a `Box<T> where T : IDisposable` over a struct whose `Dispose` writes its `N`
- **THEN** `At.N` is what it was, as in .NET, where the browser wrote it too

#### Scenario: A using over a generic class's field

- **WHEN** `using (At) { }` runs in that `Box<T>`
- **THEN** `At.N` is what it was

#### Scenario: The same body over a class

- **WHEN** either body runs over a class or a record class whose `Dispose` writes its `N`
- **THEN** `At.N` is what `Dispose` wrote, as in .NET

#### Scenario: A generic method that answers what it was handed

- **WHEN** `T Go<T>(T at) where T : IDisposable { var g = at; g.Dispose(); return at; }` runs over the struct
- **THEN** what it answers has the `N` the caller's has, which is what it was

#### Scenario: A generic body closed over the interface

- **WHEN** `IStep boxed = new Cell { N = 1 }; Go(boxed);` runs, `Go<T>(T at) where T : IStep` being `var g = at; g.Step();`
- **THEN** `boxed.N` is 2, as in .NET, where the box is one object under every name, and a `Cell` handed to the same body keeps its 1

#### Scenario: A loop's variable that a setter writes

- **WHEN** `foreach (var one in all) one.N = 5;` runs in a body generic over `T : IStep`, over a list of structs
- **THEN** every element keeps the `N` it had, as in .NET, and a class's elements each hold 5

#### Scenario: A value the body boxes

- **WHEN** `static void Of<T>(T held) { if (held is IStep s) s.Step(); }` runs over a struct
- **THEN** the caller's struct keeps its `N`, as in .NET, where the `T` is held to nothing

#### Scenario: A null-conditional call on an element

- **WHEN** `All[at++]?.Step();` runs over an array of structs held as `T[]`
- **THEN** the element is written, `at` is one more, and no other name of the element's value is written

#### Scenario: A generic body no struct is written through

- **WHEN** a body is generic over a `T` held to nothing, to `class`, or to an interface whose members only read every struct that answers it
- **THEN** its module takes no copy
