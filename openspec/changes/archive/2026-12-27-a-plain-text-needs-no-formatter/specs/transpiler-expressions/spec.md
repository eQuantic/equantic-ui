# transpiler-expressions

## ADDED Requirements

### Requirement: The formatter is called by a format

The compiler SHALL write a value C# gives no format, in a hole, a concatenation, a `ToString()`, a tuple's or a record's text and an
argument of `string.Join`, as a call of the plain text, which says the number's type where the value cannot. It SHALL call the formatter
only where C# names a format. An alignment SHALL pad the text it is given. Each text SHALL be the one .NET writes in the culture in force.

#### Scenario: A count in a hole

- **WHEN** a page interpolates an `int` with no format
- **THEN** its module calls the plain text with `int32`, and nothing of the formatter

#### Scenario: A negative number in Swedish

- **WHEN** a program evaluates `$"{-5}|{-1.5}|{-2.50m}"` in `sv-SE`
- **THEN** the text is `−5|−1,5|−2,50`, with the culture's U+2212, as in .NET

#### Scenario: An aligned hole

- **WHEN** a program evaluates `$"[{none,4}][{pair,12}]"` with a null `int?` and a tuple
- **THEN** each is its own text, nothing included, in the width named, as in .NET
