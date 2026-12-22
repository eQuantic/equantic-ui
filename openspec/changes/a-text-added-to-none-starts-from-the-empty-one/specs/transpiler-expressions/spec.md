## ADDED Requirements

### Requirement: A text added to a target that holds none starts from the empty text

A `+=` whose operator is C#'s concatenation SHALL leave its target holding the text .NET leaves there, whatever the target is
(a variable, a field, a property, an element, an entry, a `ref` parameter, a member behind `?.`, an `object`) and whatever is
added: a null target SHALL count as the empty text, and its receiver and its index SHALL be evaluated once. A target known to
hold a text SHALL keep JavaScript's own `+=`. An array's element SHALL count as one that may be null wherever it is read into
a text, since a new array's elements are, whatever their type is annotated.

#### Scenario: A null text

- **WHEN** `string? s = null; s += "a";` runs
- **THEN** `s` is `a`, as in .NET; it was `nulla`

#### Scenario: A number added to a null text

- **WHEN** `string? s = null; s += 1; s += 2;` runs
- **THEN** `s` is the text `12`, as in .NET; it was the number 3

#### Scenario: An element nothing was written to

- **WHEN** `var parts = new string[2]; parts[0] += "a";` runs in code with nullable annotations on
- **THEN** `parts[0]` is `a`, as in .NET; it was `nulla`

#### Scenario: A target reached through a call

- **WHEN** `Get().Field += "a"` runs over a null field
- **THEN** the field is `a` and `Get` ran once, as in .NET

#### Scenario: A text built in a loop

- **WHEN** `var s = ""; foreach (var part in parts) s += part;` is written, `parts` a list of texts that are not null
- **THEN** the loop writes `s += part`
