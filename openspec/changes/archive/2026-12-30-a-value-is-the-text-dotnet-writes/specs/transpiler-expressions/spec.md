## ADDED Requirements

### Requirement: A null is no text, whatever its type says

A null SHALL add nothing to a text it is added to or written into, wherever it comes from: a `ToString` that answers one, called or reached through
a concatenation, a hole, `string.Concat`, `string.Join` or `string.Format`, a `dynamic` that holds none, an interface that holds none, a type's own conversion
to a `string`, and a `string` whose type says it is never null: an array's element a field, a property or an indexer hands on, a member of a default
struct, an element of an array of tuples, a `null!`, a deconstructed part, a lambda's parameter, an `out`, and a member of a state a method replaced after the flow
analysis asked it, through an alias, a copy made by `with`, a pattern's variable, a tuple or a deconstruction.

#### Scenario: A ToString that answers null

- **WHEN** `x + "a" + $"{x}"` runs over `class Quiet { public override string? ToString() => null; }`, held as itself and as an `object`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: A null dynamic

- **WHEN** `dynamic? d = null; d += "a"; return d;` runs
- **THEN** it answers `a`, as .NET does; it answered `nulla`

#### Scenario: An element a property hands on

- **WHEN** `One + "a"` runs over `string One => _v[0]` and `_v = new string[2]`
- **THEN** it answers `a`, as .NET does

#### Scenario: A state replaced after it was asked

- **WHEN** a method returns where `_state.Error` is null, calls `Load()`, which puts a state whose `Error` is null in `_state`, and answers `"E:" + s.Error` over `var s = _state`
- **THEN** it answers `E:`, as .NET does

### Requirement: An object added to a dynamic is refused

A `+` or a `+=` of an `object` and a `dynamic`, in either order, SHALL fail the build with EQ1004 naming the sum: .NET binds it when it runs, a concatenation where the
`dynamic` holds a string and a `RuntimeBinderException` where it holds anything else, and nothing at build tells which. A sum of two `dynamic`s, one
of either beside a `string`, one beside a sum that already adds a `string`, and one whose sides are cast to the types they hold SHALL build. What is added after
such a sum SHALL be written as text, as C#'s concatenation writes it.

#### Scenario: An object after a text

- **WHEN** `dynamic d = 1; object o = 2; return d + " " + o + true;` runs
- **THEN** it answers `1 2True`, as .NET does

#### Scenario: A number added to an object

- **WHEN** a page holds `object total = 1; dynamic step = 2; total += step;`
- **THEN** the build fails with one EQ1004 that names `total += step`; the browser answered `12`, where .NET throws
