## MODIFIED Requirements

### Requirement: An explicit Deconstruct call assigns every out

A call of a positional record's own `Deconstruct`, written with its outs, SHALL evaluate the record once and SHALL assign
each out the record's member of that part's name, reading a discarded part too, whether the record is the build's or the
SDK's. A record class SHALL be taken first, and a record struct SHALL be read from the variable that holds it when each part
is assigned, as C# calls a struct's method on the variable itself. Then the place each out names SHALL be taken, in the
order they are written, and only then SHALL the parts be read and assigned, in the order the record declares them, whatever
order names them. A field of a struct or of a tuple SHALL be written in the variable that holds the value when it is
assigned, and SHALL change no other name that holds the value, the record included. A `Deconstruct` the app wrote SHALL be called. A method group of a record's own `Deconstruct` SHALL fail the build with EQ2004.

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

- **WHEN** `s.Deconstruct(out xs[Reset()])` runs over a record struct holding 1, `Reset` giving `s` a value holding 9
- **THEN** the element is 9, as in .NET, and it is 1 over a record class

### Requirement: A method group on base or of an extension binds what C# binds

A method group on `base` SHALL call the base's method on this object, a record's own `Deconstruct` SHALL fail the build with EQ2004 there as on any receiver, and a method group of an
extension method the build compiles SHALL be bound on the home its call goes to, with the receiver
first and read once. A group of an extension no source of the build declares SHALL be the delegate
its call is, and SHALL fail the build with that call's refusal where the call has no translation.

#### Scenario: A group on base

- **WHEN** `Func<string> quiet = base.Sound` is made in a class that overrides `Sound`, and called
- **THEN** it answers the base's `Sound`, and the module that holds it parses

#### Scenario: A group of an extension

- **WHEN** `Func<string> twice = s.Twice` is made over an extension method `Twice`, and called
- **THEN** it answers what `s.Twice()` answers, and a receiver that is a call has run once

#### Scenario: A group of an extension of the platform

- **WHEN** `Func<bool> any = list.Any` is made over the BCL's `Enumerable.Any`, and called
- **THEN** it answers what `list.Any()` answers, where the build failed with EQ2004

#### Scenario: A group of an extension nothing emits

- **WHEN** `Func<IEnumerable<int>> shuffled = list.Shuffle` is made over the BCL's `Enumerable.Shuffle`
- **THEN** the build fails with EQ2004 naming `System.Linq.Enumerable.Shuffle`

## ADDED Requirements

### Requirement: The parentheses around a call's method mean nothing

A call whose method is written in parentheses, a member access or a name, SHALL be the call without them, whatever lowers
it: its receiver evaluated once, its arguments bound to the same parameters, its outs assigned, and a value it writes its
state of copied first. A callee the parentheses hold together, `(first ?? second)(x)`, SHALL be called as the value it is.

#### Scenario: A record's own Deconstruct

- **WHEN** `(Make().Deconstruct)(out var a, out var b)` runs over a record holding 3 and 4
- **THEN** `a` is 3, `b` is 4, and `Make` has run once

#### Scenario: A method of the platform

- **WHEN** `("b".ToUpperInvariant)()` is compiled
- **THEN** it answers `B`, where the build failed with EQ2004

### Requirement: An underscore is a discard only where nothing has that name

An `out _`, a target `_` of an assignment and one of a tuple's SHALL be discarded where C# binds it to no variable, its
value evaluated all the same, and SHALL assign the variable, the parameter or the field named `_` where one is in scope.

#### Scenario: A local of that name

- **WHEN** `int _ = 1; Set(out _); return _;` runs, `Set` assigning 9
- **THEN** it answers 9, where the browser answered 1

#### Scenario: One among a tuple's targets

- **WHEN** `int a; (a, _) = (1, Next()); return a;` runs with nothing named `_`
- **THEN** it answers 1 and `Next` has run, where the browser threw

### Requirement: What nothing can carry back fails the build

An argument of a constructor of the build, in a `new`, a `: this(…)` or a `: base(…)`, SHALL fail the build with EQ2004,
at the argument, where the constructor would have to assign the caller's variable and cannot write it in place: every
`out` but a discarded one, and a `ref` the constructor assigns whose type is no struct or tuple the twin copies. A member
of an `extension(ref …)` block that assigns such a receiver SHALL fail with EQ2008, at the member. One that is only read
SHALL build.

#### Scenario: A number a constructor assigns

- **WHEN** `new Counter(ref n)` is compiled over a constructor that runs `n++`
- **THEN** the build fails with EQ2004 naming the type and the parameter, where the browser left `n` as it was

#### Scenario: A number a constructor reads

- **WHEN** `new Peek(ref n)` is compiled over a constructor that only reads `n`
- **THEN** it builds and reads it

#### Scenario: A block over a number

- **WHEN** `extension(ref int n) { public void Raise() { n++; } }` is compiled
- **THEN** the build fails with EQ2008, and the same member over `extension(ref Cell c)` builds

### Requirement: An error in a call whose method is in parentheses names its place

A diagnostic raised on any part of a call whose method is written in parentheses SHALL name the line and the column that part
has in the source, and a statement of a lambda handed to one SHALL map to its own line in the source map.

#### Scenario: An argument

- **WHEN** `((Twice))(1..3)` is refused
- **THEN** the error names the column of `1..3`

### Requirement: A member read or written through base is this object's

A field, and an automatic property no override can reach, SHALL be read and written on this object through `base`. A
property with a body, and one a derived type can override, SHALL run the base's accessor on this object.

#### Scenario: An automatic property

- **WHEN** a derived record reads `base.Total`, writes it and steps it
- **THEN** each reads and writes the object's `Total`, where the browser read undefined

#### Scenario: A property the derived type overrides

- **WHEN** `base.Rate = 4` runs in a type that overrides the automatic property `Rate`
- **THEN** the base's value is 4 and the override's is what it was
