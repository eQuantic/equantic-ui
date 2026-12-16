## ADDED Requirements

### Requirement: A pattern is read as .NET reads it

The twin of `Regex` SHALL read a pattern with .NET's grammar and match what .NET matches: `\w`, `\d`, `\s` and
`\b` over .NET's Unicode classes, `.` and the anchors with `\n` alone as the end of a line, `\A`, `\z` and `\Z`,
a class subtraction, the case as .NET folds it in the culture, and the options `IgnoreCase`, `Multiline`,
`Singleline`, `ExplicitCapture`, `IgnorePatternWhitespace`, `CultureInvariant` and `ECMAScript`, inline ones
scoped as .NET scopes them.

#### Scenario: A word in another alphabet

- **WHEN** `Regex.IsMatch("café", @"^\w+$")` runs
- **THEN** it answers `True`, as .NET does

#### Scenario: A carriage return before the end of a line

- **WHEN** `Regex.IsMatch("ab\r\n", "b$", RegexOptions.Multiline)` runs
- **THEN** it answers `False`, since only `\n` ends a line for .NET

### Requirement: The groups are numbered as .NET numbers them

A match's groups, a backreference and a replacement SHALL read .NET's numbers, the unnamed groups before the
named ones, whatever number the browser's engine gives each.

#### Scenario: A named group before an unnamed one

- **WHEN** `Regex.Match("ab", "(?<x>a)(b)").Groups[1].Value` runs
- **THEN** it answers `b`

### Requirement: Matching walks the text as .NET walks it

`Match`, `Matches`, `NextMatch`, `Replace`, `Split` and `Count` SHALL find the matches .NET finds from the start
they are given, one code unit past an empty match.

#### Scenario: An empty match at the end

- **WHEN** `Regex.Matches("aaa", "a*").Count` runs
- **THEN** it answers `2`

### Requirement: A replacement is read by .NET's rules

A replacement SHALL read `$1`, `${name}`, `$&`, `` $` ``, `$'`, `$+`, `$_` and `$$` as .NET reads them, and a
`MatchEvaluator` SHALL be handed each `Match`.

#### Scenario: Two groups swapped

- **WHEN** `Regex.Replace("John Smith", @"(\w+) (\w+)", "$2, $1")` runs
- **THEN** it answers `Smith, John`

### Requirement: What cannot cross is refused, never matched differently

A pattern .NET cannot parse SHALL throw the `RegexParseException` .NET throws, an `ArgumentException`, with its
message and offset. A pattern the browser cannot match as .NET does SHALL throw `NotSupportedException` naming the
construct when it is built, on the web: `RightToLeft`, `\G`, a conditional, a balancing group, a Unicode block by
name, a group name or number two groups share, a backreference under `IgnoreCase` or to a group that may not have
matched, a capture a loop may leave unset, and a loop whose body may match nothing. The build SHALL refuse `Captures`, the span members and
`[GeneratedRegex]` with a diagnostic.

#### Scenario: A pattern .NET cannot parse

- **WHEN** `new Regex("[")` runs
- **THEN** it throws `ArgumentException`

#### Scenario: A loop whose body may match nothing

- **WHEN** `new Regex("(a?)*")` runs in the browser
- **THEN** it throws `NotSupportedException`
