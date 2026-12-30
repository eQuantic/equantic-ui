## MODIFIED Requirements

### Requirement: A text added to a target that holds none starts from the empty text

A `+=` whose operator is C#'s concatenation SHALL leave its target holding the text .NET leaves there, whatever the target is
(a variable, a field, a property, an element, an entry, a `ref` parameter, a member behind `?.`, an `object`) and whatever is
added: a null target SHALL count as the empty text, and its receiver and its index SHALL be evaluated once, in a tuple's element, in
parentheses and at the end of a path behind `?.` alike. A target known to hold a text SHALL keep JavaScript's own `+=`.

What C#'s flow analysis says of a text SHALL be believed only where nothing else can write it: a member declared to hold a
null SHALL count as one that may, unless it is readonly or init-only with no getter of its own and is read off an object
nothing replaces (`this`, such a member of it, a variable no nested function shares and writes again), and so SHALL a variable
a lambda or a local function shares and a null is written to. An array's element and a span's, from either end, SHALL count as
one that may be null wherever it is read into a text, through parentheses and a `!`, a cast, an arm of a conditional or of a
switch, a `??=`, a `foreach` over an array, and a variable it was written to, by an assignment, a deconstruction of a tuple or
a pattern that takes a null, since a new array's elements are, whatever their type is annotated. What a call answers SHALL be
believed, the elements of an array a loop calls for (`text.Split(' ')`) included, and so SHALL those a `readonly` field's array
is written with where no constructor gives the field another.

None of that SHALL be believed in a build where the app or a project it references sets another `Nullable` than `enable`, or a
file turns annotations off itself. C# warned nobody there of the nulls that code hands on, and reads them everywhere else as
texts that are there. In such a build a text SHALL count as one that may be null unless nothing can have left it so: a constant, a
text put together, an object made in place, what a member of .NET's says it answers, a choice between those, and a variable given
nothing else. What an `as` finds, an element of a tuple, what an operator or a conversion of a type's own answers, and a member the
source declares in one of .NET's namespaces SHALL be none of those.

Two files that turn annotations off SHALL NOT make such a build: one a tool generated, and one that holds nothing but migrations of
Entity Framework's, which hand nothing on. A member that says nothing of whether it answers a null, one of a generated file and one
of a package compiled with annotations off, SHALL count by itself as one that may, in every build, however its answer arrives: a
call, an element, an `out` or a `ref`, a part taken apart, a pattern, an operator. A type C# infers from one SHALL be believed, as
it says the text is there. What an `as` finds SHALL count as one that may be null whatever a `!` says of it.

A type's own conversion to a text SHALL be what is added, a class's and a struct's alike, and a null of a nullable struct
SHALL be converted to a null, with no call to the operator, which adds nothing. On the left of a `??` it SHALL run over the
value alone, once, and what it answers SHALL be the answer, a null included. A nullable number converted by a type's own
operator SHALL reach it as the type the operator takes, wherever C# writes no cast: a `foreach`, a tuple, a spread.

A write behind `?.` of a member of a value, a tuple or a struct, SHALL leave every other name of that value as it was,
whatever the path to it goes through, a property, a list or an index that is worked out, each read once. One that reaches
its object through a dictionary's entry or an indexer of the app's SHALL read it as .NET reads it, a key that is not there
throwing.

#### Scenario: A null text

- **WHEN** `string? s = null; s += "a";` runs
- **THEN** `s` is `a`, as in .NET; it was `nulla`

#### Scenario: A number added to a null text

- **WHEN** `string? s = null; s += 1; s += 2;` runs
- **THEN** `s` is the text `12`, as in .NET; it was the number 3

#### Scenario: An element nothing was written to

- **WHEN** `var parts = new string[2]; parts[0] += "a";` runs in code with nullable annotations on
- **THEN** `parts[0]` is `a`, as in .NET; it was `nulla`

#### Scenario: A field another method writes

- **WHEN** `_log = "x"; Clear(); _log += "a";` runs over a `string? _log` that `Clear` sets to null
- **THEN** `_log` is `a`, as in .NET, where C#'s flow analysis still takes it for a text

#### Scenario: A record held in a field that is replaced

- **WHEN** `if (_p.Nick is null) return ""; Swap(); return "x" + _p.Nick;` runs over a record whose `Nick` is a `string?`, and
  `Swap` puts another record, whose `Nick` is null, in `_p`
- **THEN** it answers `x`, as in .NET; it was `xnull`

#### Scenario: A null of a struct with a conversion to a text

- **WHEN** `Email? e = null; return "a" + e;` runs over a struct with an implicit conversion to `string`
- **THEN** it answers `a`, as in .NET, and the operator is not called

#### Scenario: A type's own conversion on the left of a `??`

- **WHEN** `Email? e = new Email("a"); return "x" + (e ?? "d");` runs over a struct with an implicit conversion to `string`
- **THEN** it answers what the conversion does; it was the struct's name

#### Scenario: A value of a property's object written behind a guard

- **WHEN** `var copy = b.Next.Pair; b?.Next.Pair.N = 5;` runs, `Next` a property and `Pair` a tuple
- **THEN** `copy.N` is as it was and `b.Next.Pair.N` is 5; the write was lost

#### Scenario: A pair written behind a guard

- **WHEN** `var copy = b.Pair; b?.Pair.Name += "a";` runs
- **THEN** `copy.Name` is what it was, as in .NET

#### Scenario: A target reached through a call

- **WHEN** `Get().Field += "a"` runs over a null field
- **THEN** the field is `a` and `Get` ran once, as in .NET

#### Scenario: A path behind a guard whose getter answers another object each time

- **WHEN** `b?.Current.Field += "a"` runs
- **THEN** `Current` is read once, and the text is added to the field of the object it answered

#### Scenario: A text built in a loop

- **WHEN** `var s = ""; foreach (var part in parts) s += part;` is written, `parts` a list of texts that are not null
- **THEN** the loop writes `s += part`

#### Scenario: A null text of a library that leaves annotations off

- **WHEN** a page of a project with `<Nullable>enable</Nullable>` shows `"[" + Names.Nobody() + "]"`, and `Nobody` answers a null
  `string` in a class library whose project sets no `Nullable`
- **THEN** the page shows `[]`, as in .NET; it showed `[null]`

#### Scenario: One that arrives through an inferred type

- **WHEN** the same page shows `Names.People.Select(one => one.Name).First()`, the `Name` of a record of that library left null
- **THEN** it shows nothing, as in .NET

#### Scenario: One handed on by the page's own record

- **WHEN** the same page shows `new Holding(Names.Nobody()).Name`, over its own `record Holding(string Name)`
- **THEN** it shows nothing, as in .NET

#### Scenario: A text put together beside such a library

- **WHEN** a page of that build writes `var text = "["; text += "a".Trim(); return text + "]";`
- **THEN** its module holds no guard for `text`

#### Scenario: A member of a package compiled with annotations off

- **WHEN** a page of a build whose projects all set `<Nullable>enable</Nullable>` shows `"[" + order.Name + "]"`, over an `Order`
  of a package that sets none
- **THEN** its module guards `order.Name`, and no text of the app's own

#### Scenario: A migration with annotations off

- **WHEN** a project with `<Nullable>enable</Nullable>` holds a migration as `dotnet ef` writes one, `#nullable disable` on its
  first line
- **THEN** its pages are written as they are without it
