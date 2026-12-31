## RENAMED Requirements

- FROM: `### Requirement: A null is no text where C# says one may arrive`
- TO: `### Requirement: A null a value answers is no text`

## MODIFIED Requirements

### Requirement: A text added to a target that holds none starts from the empty text

A `+=` whose operator is C#'s concatenation SHALL leave its target holding the text .NET leaves there, whatever the target is
(a variable, a field, a property, an element, an entry, a `ref` parameter, a member behind `?.`, an `object`) and whatever is
added: a null target SHALL count as the empty text, and its receiver and its index SHALL be evaluated once, in a tuple's element, in
parentheses and at the end of a path behind `?.` alike. A target known to hold a text SHALL keep JavaScript's own `+=`.

A `string` SHALL be added, or read into a text, as it is only where the build proves it holds one, by what makes it, and SHALL be read as
itself or as the empty text everywhere else, whatever its type says and whatever C#'s flow analysis says of it. These are proofs:

- a constant that is not null, a concatenation and an interpolated string,
- what a member of .NET's declared to answer a `string` answers, unless a type of the app's may override it (`Exception.Message`) or it hands
  on what the app gave it, a `T` (`list[0]`) or a tuple's item,
- a method, a getter or a conversion of the app's that nothing overrides, each `return` of which hands back a proved text,
- a variable each of whose values is a proved text, an element of an array written in the loop or of one .NET answers (`text.Split(' ')`), what a
  pattern that takes no null named (`o is string s`), or a value C# says may be null where its flow analysis says the variable holds none, which
  a test of the variable settled. A `!` SHALL settle nothing, in the read (`s!`) or in a value the variable takes (`s = s!`), and nor SHALL a type
  that says a null never arrives, an array's (`new string[] { Find() }`) or a parameter's marked `[DisallowNull]`, or what an annotation says: a
  comparison with a value that may hold none (`s == parts[0]`) or by an operator the app writes, an `Equals`, a value that fills a parameter marked
  `[NotNull]` or `[NotNullWhen]`, a method of the app's marked `[DoesNotReturn]`, and a value that fills one marked `[DoesNotReturnIf]`,
  `Debug.Assert`'s among them. A value fills a parameter as an argument, as the receiver of an extension, as the operand of an operator or of a
  type's own conversion, in an `await` and in a loop, and a parameter of .NET's SHALL be believed only where no type of the app's may answer in its
  place (`IParsable<T>.TryParse`). A variable that a lambda or a local function shares and that is written after its declaration SHALL be proved by
  its values alone, and one held by reference, or that a `ref` local names, by nothing,
- a conditional, a `switch`, a `??`, a cast and an assignment, by the values they hand on, a type's own conversion on the left of a `??` among
  them. An `as` proves a text only of a text. A `throw` in the place of a value hands on none. A value a type's own conversion made SHALL be what
  that conversion answers, in an assignment, a deconstruction and a loop alike, and never the object it was made from.

An object added to a text, or read into one, SHALL be read as itself or as the empty text wherever nothing proves it is there, whatever its type says:
one the code makes, `this`, one a pattern named, one a `catch` caught and one a test of its variable settled are there.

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

- **WHEN** `var s = ""; foreach (var part in text.Split(' ')) s += part;` is written
- **THEN** the loop writes `s += part`, and over a `List<string>`, which may hold a null, `s += part ?? ''`

#### Scenario: A text its type says is never null

- **WHEN** `new Forgiven().Name + "a"` runs over `class Forgiven { public string Name = null!; }`, and `_first = parts[0]; _first += "a";` over
  `var parts = new string[2]` and a field `string _first`
- **THEN** each answers `a`, as .NET does; each answered `nulla`

#### Scenario: An element handed on by a member

- **WHEN** `One + "a" + this[1]` runs over `string One => _v[0]` and `string this[int i] => _v[i]`, `_v` a `new string[2]`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: A null in a loop, a query and an `out`

- **WHEN** `foreach (var (a, i) in new[] { ("x", 1), (null!, 2) }) s += a + i;` runs, `Select(x => x + "a")` over a `new string[2]`, and a text
  added to what a local function wrote to an `out string` from an array's element
- **THEN** they answer `x12`, `a` twice and `a`, as .NET does

#### Scenario: A test that rests on an annotation

- **WHEN** `string? s = None(); var parts = new string[1]; if (s == parts[0]) return s + "a";` runs, over a `None` that answers null
- **THEN** it answers `a`, as .NET does, where C#'s flow analysis takes `s` for a text

#### Scenario: A receiver and an operand an annotation speaks of

- **WHEN** `s.HasWords() ? s + "a" : ""` runs over a null `s` and `extension([NotNullWhen(true)] string? s) { public bool HasWords() => true; }`, and
  `new Guard(s != null); return s + "a";` over a constructor whose parameter is marked `[DoesNotReturnIf(false)]` and that throws nothing
- **THEN** each answers `a`, as .NET does; each answered `nulla`

#### Scenario: A parameter that says no null is handed to it

- **WHEN** `static string Of([DisallowNull] string? s) => s + "a";` is called as `Of(null!)`
- **THEN** it answers `a`, as .NET does

#### Scenario: A type's own conversion that answers none

- **WHEN** `string x = shape; return x + "a";` runs, and `(string x, int n) = (shape, 1); return x + "a";`, over a class whose implicit conversion to
  `string` answers a null
- **THEN** each answers `a`, as .NET does

#### Scenario: An array written in a loop that says it holds no null

- **WHEN** `foreach (var x in new string[] { Find() }) s += x + "a";` runs over a `Find` that answers a null
- **THEN** `s` is `a`, as in .NET

#### Scenario: An object that is not there

- **WHEN** `xs[0] + "a" + $"{xs[0]}"` runs over `var xs = new Shape[1]`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: Another object read as a text

- **WHEN** `object o = 5; var s = o as string; return s + "a";` runs
- **THEN** it answers `a`, as .NET does

#### Scenario: A null forgiven

- **WHEN** `string? s = None(); s = s!; return s + "a";` runs, and `return s! + "a"`, over a `None` that answers null
- **THEN** each answers `a`, as .NET does

#### Scenario: A tuple's item

- **WHEN** `(parts[0], 1).Item1 + "a"` runs over `var parts = new string[1]`, and `t.Error + "a"` over `var t = (_state.Error, 2)`, whose `Error` holds null
- **THEN** each answers `a`, as .NET does

#### Scenario: A state replaced after it was asked

- **WHEN** `if (_state.Error is null) return ""; Load(); var s = _state; return "E:" + s.Error;` runs over a record whose `Error` is a `string?`, and
  `Load` puts another record, whose `Error` is null, in `_state`
- **THEN** it answers `E:`, as in .NET; it was `E:null`

#### Scenario: A member of the app's that always answers a text

- **WHEN** `Spoken(day) + "a"` is written over `static string Spoken(int day) => $"day {day}"`
- **THEN** it is JavaScript's own `+` of the two, with no guard

### Requirement: A null a value answers is no text

A null SHALL add nothing to a text it is added to or written into, whichever way it arrives: from a `ToString` nothing proves to answer a text, the
type's, that of what the type derives from or that of a class of the app's that derives from the type, a library's type included, called or reached
through a concatenation, a hole, `string.Concat`, `string.Join` or `string.Format`, a `dynamic` that holds none, an interface that holds none, a
type's own conversion to a `string` and a null constant.

#### Scenario: A ToString that answers null

- **WHEN** `x + "a" + $"{x}"` runs over `class Quiet { public override string? ToString() => null; }`, held as itself and as an `object`
- **THEN** it answers `a`, as .NET does; it answered `nullanull`

#### Scenario: A class held as the one it derives from

- **WHEN** `Plain x = new Mute(); return x + "a";` runs over `class Plain { }` and `class Mute : Plain { public override string? ToString() => null; }`
- **THEN** it answers `a`, as .NET does; it answered `nulla`

#### Scenario: A library's class an app derives from

- **WHEN** a library writes `shape + "!"` over its `class Shape { public override string? ToString() => "shape"; }`, and the app declares
  `class Quiet : Shape { public override string? ToString() => null; }`
- **THEN** the library's module asks the value for its text and adds nothing for a null, and a save that changes what `Quiet` answers writes it again

#### Scenario: A null dynamic

- **WHEN** `dynamic? d = null; d += "a"; return d;` runs
- **THEN** it answers `a`, as .NET does; it answered `nulla`

#### Scenario: A ToString that hands on a member nobody wrote

- **WHEN** `new Unsaid() + "a"` runs over `class Unsaid { public string Name = null!; public override string ToString() => Name; }`
- **THEN** it answers `a`, as .NET does; it answered `nulla`
