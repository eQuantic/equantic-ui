## ADDED Requirements

### Requirement: A base's text is the base's, or the name of what the object is

`base.ToString()` SHALL answer the text the app's base writes, a record's synthesized one included, and where no base of the app's
says one, the full name of what the object is, as `Object.ToString` and `ValueType.ToString` answer it: a class derived from the one
that asks answers its own. The text C# writes for a record SHALL be the base's name over the members of what the object is, or over
what a `PrintMembers` of the app's appends for it, since the one it calls is virtual. A record over one whose `ToString` is sealed SHALL have that one's text, since C# writes it none
of its own. In a generic type, whose name carries type arguments the browser does not hold, in a component, and over a class of
.NET's that writes a text of its own, an exception, it SHALL fail the build with EQ1004, which says to write the text, and so SHALL
a generic type derived from one whose text is its name. An abstract generic type SHALL be written, since no object is ever one, and
what a member kept on the server asks its base SHALL refuse nothing. `base.Equals` and `base.GetHashCode` SHALL answer as `Object`
and `ValueType` answer them: a struct's compares its fields, and never asks the `Equals` the struct wrote over it, and the
`Equals(object)` C# writes for a record compares what the object is, since the `Equals` it calls is virtual.

#### Scenario: A class with no base of the app's

- **WHEN** `class Quoted { public override string ToString() => "[" + base.ToString() + "]"; }` and `class OverQuoted : Quoted { }`
  are declared in `My.App`
- **THEN** their texts are `[My.App.Quoted]` and `[My.App.OverQuoted]`, where the bundle failed on a `super` handed on as a value

#### Scenario: A base that writes its own

- **WHEN** a record `OverRec(int B) : Rec(B)`, over `Rec(int A)`, overrides `ToString` with `"of " + base.ToString()`
- **THEN** `new OverRec(2)` writes `of Rec { A = 2, B = 2 }`

#### Scenario: A record over one whose text is sealed

- **WHEN** a record `Last(string N) : OverSealed(0.1f)` is written, over `OverSealed(float W) : Rec(1)`, which seals
  `ToString() => base.ToString() + "!"`
- **THEN** `new Last("n")` writes `Rec { A = 1, W = 0.1, N = n }!`, where it wrote a text of its own

#### Scenario: A base's text over a PrintMembers of the app's

- **WHEN** `record Closed(int A) : Low(A)` seals `ToString() => "of " + base.ToString()`, and `record Under(int A) : Closed(A)` declares a `PrintMembers` that appends `under`
- **THEN** `new Under(1)` writes `of Low { under }`, as in .NET

#### Scenario: A record that asks its base whether another is equal

- **WHEN** a record `Upper(int A, int B) : Lower(A)` writes `public bool Same(object o) => base.Equals(o);`
- **THEN** `new Upper(1, 2).Same(new Upper(1, 3))` is false, where it was true

#### Scenario: A struct whose Equals asks its base

- **WHEN** a struct `Pair` writes `public override bool Equals(object? other) => base.Equals(other);`
- **THEN** two of the same fields are equal and two of different ones are not, where the call ran the stack out
