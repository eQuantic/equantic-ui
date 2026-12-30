## ADDED Requirements

### Requirement: A null is no text where C# says one may arrive

A null SHALL add nothing to a text it is added to or written into, where C#'s types say it may be one: a `ToString` declared to answer it, by the
type, by what the type derives from or by a class of the app's that derives from the type, called or reached through a concatenation, a hole,
`string.Concat`, `string.Join` or `string.Format`, a `dynamic` that holds none, an interface that holds none, a type's own conversion to a `string`
and a null constant. A `string` declared to hold a text and given none is outside this (#2894).

#### Scenario: A ToString that answers null

- **WHEN** `x + "a" + $"{x}"` runs over `class Quiet { public override string? ToString() => null; }`, held as itself and as an `object`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: A class held as the one it derives from

- **WHEN** `Plain x = new Mute(); return x + "a";` runs over `class Plain { }` and `class Mute : Plain { public override string? ToString() => null; }`
- **THEN** it answers `a`, as .NET does; it answered `nulla`

#### Scenario: A null dynamic

- **WHEN** `dynamic? d = null; d += "a"; return d;` runs
- **THEN** it answers `a`, as .NET does; it answered `nulla`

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
