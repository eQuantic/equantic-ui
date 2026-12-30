## MODIFIED Requirements

### Requirement: What cannot cross is refused, never matched differently

A pattern .NET cannot parse SHALL throw the `RegexParseException` .NET throws, an `ArgumentException`, with its
message and offset: the error of .NET's first reading, which takes every escape, class and comment of the pattern,
before one only its second reading meets. A pattern the browser cannot match as .NET does SHALL throw `NotSupportedException` naming the
construct when it is built, on the web: `RightToLeft`, `\G`, a conditional, a balancing group, a Unicode block by
name, a group name or number two groups share, a backreference under `IgnoreCase` or to a group that may not have
matched, a backreference a loop reads before its group closes, a capture a loop may leave unset, and a loop whose
body may match nothing. Under `NonBacktracking`, a lookaround, an atomic group and a backreference SHALL throw the
`NotSupportedException` .NET throws, with its message. The build SHALL refuse `Captures`, the span members and,
in client code, a member marked `[GeneratedRegex]` with a diagnostic.

#### Scenario: A pattern .NET cannot parse

- **WHEN** `new Regex("[")` runs
- **THEN** it throws `ArgumentException`

#### Scenario: Two errors in one pattern

- **WHEN** `new Regex(@"*a\q")` runs
- **THEN** it throws .NET's `RegexParseException` for the escape, at offset 4, and not for the `*` that follows nothing

#### Scenario: A lookahead under NonBacktracking

- **WHEN** `new Regex("(?=a)b", RegexOptions.NonBacktracking)` runs
- **THEN** it throws .NET's `NotSupportedException`, whose message names the lookahead

#### Scenario: A loop whose body may match nothing

- **WHEN** `new Regex("(a?)*")` runs in the browser
- **THEN** it throws `NotSupportedException`
