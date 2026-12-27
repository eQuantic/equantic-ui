## MODIFIED Requirements

### Requirement: An explicit Deconstruct call assigns every out

A call of a positional record's own `Deconstruct`, written with its outs, SHALL evaluate the record once and SHALL assign
each out the record's member of that part's name, reading a discarded part too, whether the record is the build's or the
SDK's. A record class SHALL be taken first, and a record struct SHALL be read from the variable that holds it when each part
is assigned, as C# calls a struct's method on the variable itself, whether or not a member of it is written. Then the place
each out names SHALL be taken, in the order they are written, and only then SHALL the parts be read and assigned, in the
order the record declares them, whatever order names them. A field of a struct or of a tuple SHALL be written in the
variable that holds the value when it is assigned, and SHALL change no other name that holds the value, the record included.
A `Deconstruct` the app wrote SHALL be called. A method group of a record's own `Deconstruct` SHALL be the delegate its call
is, on `base` and on `this` as on any receiver.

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

#### Scenario: A record struct a place replaces

- **WHEN** `s.Deconstruct(out xs[Reset()])` runs over a `readonly record struct` holding 1, `Reset` giving `s` a value holding 9
- **THEN** the element is 9, as in .NET, and it is 1 over a record class

#### Scenario: The base's own, as a delegate

- **WHEN** `Parts take = base.Deconstruct; take(out var a, out var b);` runs in a record derived from `Place(int X, int Y)`
- **THEN** `a` and `b` are this object's `X` and `Y`, where the browser threw when the delegate was made

## ADDED Requirements

### Requirement: The parentheses around a call's method mean nothing

A call whose method is written in parentheses, a member access or a name, SHALL be the call without them, whatever lowers it:
its receiver evaluated once, its arguments bound to the same parameters, its outs assigned, and a value it writes copied
first. A callee the parentheses hold together, `(first ?? second)(x)`, SHALL be called as the value it is. A diagnostic
raised on any part of such a call SHALL name the line and the column that part has in the source, and a statement of a
lambda handed to one SHALL map to its own line in the source map.

#### Scenario: A record's own Deconstruct

- **WHEN** `(Make().Deconstruct)(out var a, out var b)` runs over a record holding 3 and 4
- **THEN** `a` is 3, `b` is 4, and `Make` has run once

#### Scenario: A method of the platform

- **WHEN** `("b".ToUpperInvariant)()` is compiled
- **THEN** it answers `B`, where the build failed with EQ2004

#### Scenario: An argument that is refused

- **WHEN** `((Twice))(1..3)` is refused
- **THEN** the error names the column of `1..3`

### Requirement: An underscore is a discard only where nothing has that name

An `out _`, a target `_` of an assignment and one of a deconstruction SHALL be discarded where C# binds it to no variable, its
value evaluated all the same, and SHALL assign the variable, the parameter or the field named `_` where one is in scope.

#### Scenario: A local of that name

- **WHEN** `int _ = 1; Set(out _); return _;` runs, `Set` assigning 9
- **THEN** it answers 9, where the browser answered 1

#### Scenario: One among a tuple's targets

- **WHEN** `int a; (a, _) = (1, Next()); return a;` runs with nothing named `_`
- **THEN** it answers 1 and `Next` has run, where the browser threw
