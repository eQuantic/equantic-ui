# Spec delta

## ADDED Requirements

### Requirement: An explicit Deconstruct call assigns every out

A call of a positional record's own `Deconstruct`, written with its outs, SHALL evaluate the record once and SHALL assign
each out the record's member of that part's name, reading a discarded part too, whether the record is the build's or the
SDK's. The record SHALL be taken first, then the place each out names, in the order they are written, and only then SHALL
the parts be read and assigned, in the order the record declares them, whatever order names them. A field of a struct or
of a tuple SHALL be written in the variable that holds the value when it is assigned, and SHALL change no other name that
holds the value, the record included. A `Deconstruct` the app wrote SHALL be called. A method group of a record's own `Deconstruct` SHALL fail the build with EQ2004.

#### Scenario: A record's own Deconstruct

- **WHEN** `pair.Deconstruct(out var a, out var b)` runs over `record Pair(int A, int B)` holding 1 and 2
- **THEN** `a` is 1 and `b` is 2, as in .NET, where the browser threw

#### Scenario: Outs named out of order

- **WHEN** `new Pair(1, 2).Deconstruct(B: out c, A: out c)` runs
- **THEN** `c` is 2, since `A` is read and assigned before `B`, as in .NET

#### Scenario: A place another out of the call moves

- **WHEN** `i` is 0 and `new Pair(3, 4).Deconstruct(B: out xs[i], A: out i)` runs
- **THEN** `xs[0]` is 4 and `i` is 3, since the element is taken before `i` is assigned, as in .NET

#### Scenario: Beside an overload the app wrote

- **WHEN** the record also declares `Deconstruct(out int sum)`, and both are called
- **THEN** each call assigns its own outs

#### Scenario: A null-conditional call

- **WHEN** `none?.Deconstruct(out a, out b)` runs over a null record
- **THEN** `a` and `b` keep their values

#### Scenario: A record of the vocabulary

- **WHEN** a page calls `token.Deconstruct(out var light, out var dark)` over a `ColorToken`
- **THEN** both colours are assigned

### Requirement: An out or a ref into a member of a value writes that variable's value alone

A call that takes an `out` or a `ref` naming a member of a mutable struct or of a tuple SHALL change the value of the
variable, field or array element it names, and SHALL leave every other name that holds the value as it was, as an
assignment to that member does.

#### Scenario: A value two variables hold

- **WHEN** `var b = a; Read(out a.X, out a.Y);` runs over a mutable struct
- **THEN** `b.X` and `b.Y` keep what they held, as in .NET, where the browser changed them too

#### Scenario: A value an earlier out of the call hands over

- **WHEN** `put.Deconstruct(out cell, out cell.Value)` runs over `record Put(Cell At, int Value)`
- **THEN** `cell.Value` is the record's `Value`, and `put.At.Value` keeps what it held

### Requirement: A method of the SDK's hands its outs back to an app

A call from an app's code of a method the SDK ships a twin of SHALL answer the method's own value and SHALL assign its
outs and refs, as a call of a method of the app's own does.

#### Scenario: A TryParse of the spreadsheet's

- **WHEN** a page calls `SheetReference.TryParse("??", 10, 10, out var range)`
- **THEN** it answers false, and for `"B2"` it answers true with the range assigned, where it was always true and the
  range had no value

### Requirement: A generic method's bare group is the group its plain name is

A method group written bare with its type arguments SHALL be written as the same method's group without them: the static
of its type, the function of a static class that crosses as functions, the static of a generic class's closed type, or
the instance's method bound to `this`.

#### Scenario: A static generic method

- **WHEN** `Func<int, int> pick = Pick<int>` is made inside the type that declares `static T Pick<T>(T value)`, and called
- **THEN** it answers what `Pick(3)` answers, where the module named `Pick`, which nothing declares

#### Scenario: An instance's generic method

- **WHEN** `Func<string, string> mine = Mine<string>` is made on an object and called
- **THEN** it runs on that object
