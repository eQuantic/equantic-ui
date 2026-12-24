## ADDED Requirements

### Requirement: A text added to a target that holds none starts from the empty text

A `+=` whose operator is C#'s concatenation SHALL leave its target holding the text .NET leaves there, whatever the target is
(a variable, a field, a property, an element, an entry, a `ref` parameter, a member behind `?.`, an `object`) and whatever is
added: a null target SHALL count as the empty text, and its receiver and its index SHALL be evaluated once, in a tuple's element, in
parentheses and at the end of a path behind `?.` alike. A target known to hold a text SHALL keep JavaScript's own `+=`.

What C#'s flow analysis says of a text SHALL be believed only where nothing else can write it: a member declared to hold a
null SHALL count as one that may, unless it is readonly or init-only with no getter of its own, and so SHALL a variable a
lambda or a local function shares and a null is written to. An array's element and a span's SHALL count as one that may be
null wherever it is read into a text, through a cast, an arm of a conditional or of a switch, a `foreach` over an array and
a variable it was written to, since a new array's elements are, whatever their type is annotated. What a call answers SHALL
be believed, the elements of an array a loop calls for (`text.Split(' ')`) included, and so SHALL those a `readonly` field's
array is written with.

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

#### Scenario: A target reached through a call

- **WHEN** `Get().Field += "a"` runs over a null field
- **THEN** the field is `a` and `Get` ran once, as in .NET

#### Scenario: A path behind a guard whose getter answers another object each time

- **WHEN** `b?.Current.Field += "a"` runs
- **THEN** `Current` is read once, and the text is added to the field of the object it answered

#### Scenario: A text built in a loop

- **WHEN** `var s = ""; foreach (var part in parts) s += part;` is written, `parts` a list of texts that are not null
- **THEN** the loop writes `s += part`
