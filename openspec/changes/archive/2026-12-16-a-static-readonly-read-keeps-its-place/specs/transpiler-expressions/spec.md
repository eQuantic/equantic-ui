# Spec Delta

## MODIFIED Requirements

### Requirement: A call evaluates its arguments in the order they are written

A call SHALL evaluate its arguments in the order they are written and pass each to the parameter it
binds, wherever it stands (a statement, a concise body, a field's or a property's initializer) and
whichever path places them: an app's method, a vocabulary type's constructor and a twin's. A name an argument written after it changes SHALL be read where it is written.
A variable passed by reference (`ref`, `in`), or an element whose place the call took before it, SHALL be read
when the call is made, after every argument, as the callee reads what it refers to.
An `out` argument SHALL shift none of the arguments after it.
An argument that runs nothing, whose value nothing written after it changes, SHALL be passed where it
is written, held in no temporary: a compile-time constant, a lambda, and a read of a `static readonly`
field whose containing type is `beforefieldinit`, which is a type that declares no static constructor of
its own, in source or in the assembly it is read from, seen through the implicit conversions that run no
code. That is read from the bound tree and the type's metadata, never from a name. A read of a field of a
type that declares a static constructor SHALL keep its place among the arguments, since the constructor
runs at the first read, and so SHALL a static field that is not read-only, a read through a user-defined
conversion, and a read through an explicit conversion, which can throw where it stands.

#### Scenario: Named arguments out of order

- **WHEN** `Pair(b: Log(2), a: Log(1))` runs, each argument logging what it returns
- **THEN** the call answers `1,2` and the log reads `21`, as in .NET

#### Scenario: An out argument before a named one

- **WHEN** `Try(out var found, b: 7)` runs, with `a` defaulting to 1
- **THEN** `found` holds what `a = 1, b = 7` make, as in .NET

#### Scenario: A name an argument written after it changes

- **WHEN** `var i = 1; Pair(b: i, a: ++i)` runs
- **THEN** the call answers `2,1`, as in .NET

#### Scenario: A variable passed by reference, which an argument written after it changes

- **WHEN** `var i = 1; RefPair(b: ref i, a: ++i)` runs, `RefPair` reading `a` and `b`
- **THEN** it reads `2,2`, as in .NET, where it read `2,1`

#### Scenario: In a field's initializer

- **WHEN** a class declares `public string Value = Pair(b: Log(2), a: Log(1));` and a property
  `public string Prop { get; } = Pair(b: Log(4), a: Log(3));`, and an instance is built
- **THEN** `Value` reads `1,2`, `Prop` reads `3,4`, and the log reads `2143`, as in .NET

#### Scenario: A static readonly field of a type with no static constructor

- **WHEN** `Pair(b: Steps.Small, a: Log(1))` runs, `Steps` declaring `public static readonly int Small = 4;`
  and no static constructor
- **THEN** the call answers `1,4` and the log reads `1`, as in .NET, and the twin holds `Steps.Small` in no
  temporary

#### Scenario: A static readonly field of a type with a static constructor

- **WHEN** `Pair(b: Log(2), a: Guarded.Value)` runs, `Guarded` declaring a static constructor that logs `H`
- **THEN** the log reads `2H`, as in .NET, where the constructor ran at the field's read, after `Log(2)`

#### Scenario: A static readonly field of a type read from an assembly

- **WHEN** `Pair(b: Lib.Small, a: Log(1))` runs, `Lib` read from an image where it declares field initializers and
  no static constructor, and again where it declares one
- **THEN** the first is held in no temporary, and the second keeps its place among the arguments

#### Scenario: A conversion that can throw

- **WHEN** `checked { Pair(b: (byte)Steps.Big, a: Log(1)) }` runs inside a `try`, `Big` holding 300
- **THEN** it throws before `Log` runs and the log reads nothing, as in .NET
