# Spec Delta

## MODIFIED Requirements

### Requirement: A call evaluates its arguments in the order they are written

A call SHALL evaluate its arguments in the order they are written and pass each to the parameter it
binds, wherever it stands (a statement, a concise body, a field's or a property's initializer) and
whichever path places them: an app's method, a vocabulary type's constructor and a twin's. A name an argument written after it changes SHALL be read where it is written.
A variable passed by reference (`ref`, `in`), or an element whose place the call took before it, SHALL be read
when the call is made, after every argument, as the callee reads what it refers to.
An `out` argument SHALL shift none of the arguments after it.
In a call read from its syntax (a method's, a vocabulary type's constructor, read from its arguments as written), an
argument that runs nothing and that nothing written after it changes SHALL be passed where it is written,
held in no temporary: a lambda, a compile-time constant, and a read of a `static readonly` field whose
type shows no initialization. A type of source shows none when the emitter keeps its statics as plain fields; a
type read from an assembly when it is `beforefieldinit` and its static constructor only builds values, which is
read from its IL: none of the types it builds declares a static constructor, and no constructor reads or writes an
object other than the one it builds. A reference assembly holds no static constructor to read, so none of its types
does. That is decided from the bound tree and the metadata, never from a name, on the argument the
call passes: through the implicit identity, numeric, reference, boxing and nullable conversions, and no other. An
argument SHALL keep its place when reading it runs code or can throw where it stands: a read of a field of a type
that declares a static constructor, which runs at the first read; of a type whose initializer is not a constant
(the twin runs it at the first read, and .NET never after the arguments written later); of a field that is not
read-only; a read inside the type's own initializers; and a value converted by a user-defined conversion, which
C# inserts at the parameter, by a tuple conversion, one to a nullable tuple included, or by an explicit conversion. A
constructor call read from the
bound tree (`new`, `: base(...)`, `: this(...)`) SHALL hold every argument that does something, as it does.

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

#### Scenario: A static readonly field of a type with plain statics

- **WHEN** `Pair(b: Steps.Small, a: Log(1))` runs, `Steps` declaring `public static readonly int Small = 4;`
  and nothing else that runs
- **THEN** the call answers `1,4` and the log reads `1`, as in .NET, and the twin holds `Steps.Small` in no
  temporary

#### Scenario: A static readonly field of a type with a static constructor

- **WHEN** `Pair(b: Log(2), a: Guarded.Value)` runs, `Guarded` declaring a static constructor that logs `H`
- **THEN** the log reads `2H`, as in .NET, where the constructor ran at the field's read, after `Log(2)`

#### Scenario: A static readonly field whose initializer runs

- **WHEN** `Pair(b: Lazy.Small, a: Log(1))` runs, `Lazy` declaring `public static readonly int Small = Log(4);`
- **THEN** the log reads `41`, as in .NET, and the same where the initializer throws inside a `try`: `Log(1)` never runs

#### Scenario: A read in the type's own initializers

- **WHEN** a type declares `Small = 4` and `Label = Pair(b: Small, a: Small = 7)`
- **THEN** `Label` reads `7,4`, as in .NET

#### Scenario: A user-defined conversion at the parameter

- **WHEN** `Pay(b: Steps.Small, a: Log(1))` and `Pay(b: 5, a: Log(1))` run, `Pay` taking a `Money` that an implicit
  conversion from `int` builds and logs `M`
- **THEN** each logs `M1`, as in .NET: the conversion runs where the argument is written

#### Scenario: A static readonly field of a type read from an assembly

- **WHEN** `Pair(b: Lib.Small, a: Log(1))` runs, `Lib` read from an assembly where it is `beforefieldinit` and its
  static constructor builds values only
- **THEN** it is held in no temporary, and a type that declares a static constructor, calls a method in its
  initializer, or builds a value through a constructor that does something, keeps its place among the arguments

#### Scenario: A static readonly field of a type read from a reference assembly

- **WHEN** `Pair(b: Lib.Small, a: Log(1))` runs, `Lib` read from the reference assembly of a project the app references
- **THEN** it keeps its place among the arguments, whatever its initializer does

#### Scenario: A conversion that can throw

- **WHEN** `checked { Pair(b: (byte)Steps.Big, a: Log(1)) }` runs inside a `try`, `Big` holding 300
- **THEN** it throws before `Log` runs and the log reads nothing, as in .NET
