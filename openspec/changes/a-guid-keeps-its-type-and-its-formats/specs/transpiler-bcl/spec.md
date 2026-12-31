## MODIFIED Requirements

### Requirement: A Guid is its canonical text

A Guid made from text by `Guid.Parse`, `Guid.TryParse` or `new Guid(text)` SHALL be the text .NET
writes for it, the lowercase `D` format, read from any format .NET reads (`N`, `D`, `B`, `P`, `X`, in
either case, surrounded by white space), so two spellings of one Guid SHALL be one value to `==`, a
dictionary's key, a set and its hash. A text .NET refuses SHALL be refused, and a failed `TryParse`
SHALL leave `Guid.Empty`. Written in a format, by `ToString(format)`, an interpolation, a composite format or a
`StringBuilder`, it SHALL be the text .NET writes for that format (`N`, `D`, `B`, `P`, `X`, in either case, a null and an
empty one being `D`), and a format .NET refuses SHALL throw .NET's `FormatException`. A Guid written in no format SHALL cost
the page what its text costs.

#### Scenario: Two spellings, one Guid

- **WHEN** browser-side code compares `Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950A")` with
  `Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950a")`, and adds an uppercase and a parenthesized
  spelling of one Guid to a `HashSet<Guid>`
- **THEN** the comparison is true and the set holds one Guid, as in .NET

#### Scenario: A Guid in a format of its own

- **WHEN** browser-side code writes `id.ToString("N")`, `$"{id:B}"` and `string.Format("{0:x}", id)`
- **THEN** the texts are .NET's: 32 digits with no hyphens, the hyphened digits in braces, and the four groups in hexadecimal; each was the hyphened text

#### Scenario: A format no Guid has

- **WHEN** browser-side code writes `id.ToString("Q")`
- **THEN** it throws a `FormatException` with .NET's message; it answered the hyphened text
