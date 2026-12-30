# runtime-regex Specification

## Purpose
How a regular expression written in C# answers in the browser: `System.Text.RegularExpressions` reads a pattern with
.NET's grammar and matches what .NET matches, what the browser cannot match as .NET does is refused when the pattern is
built, and only a page that uses one downloads the module that does it.

## Requirements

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

#### Scenario: A class that stands alone takes in no case peer

- **WHEN** `Regex.IsMatch("k", @"\W", RegexOptions.ECMAScript | RegexOptions.IgnoreCase)` runs
- **THEN** it answers `False`, as .NET does

#### Scenario: A hyphen after a class

- **WHEN** `Regex.Match("ana.b-c@x", @"[\w-.]+").Value` runs
- **THEN** it answers `ana.b-c`, the `-` a member of the class since a range begins with one character

#### Scenario: A comment between a letter and its quantifier

- **WHEN** `Regex.Match("aaab", "a(?#one letter)*b").Value` runs
- **THEN** it answers `aaab`

### Requirement: The groups are numbered as .NET numbers them

A match's groups, a backreference and a replacement SHALL read .NET's numbers, the unnamed groups before the
named ones, whatever number the browser's engine gives each.

#### Scenario: A named group before an unnamed one

- **WHEN** `Regex.Match("ab", "(?<x>a)(b)").Groups[1].Value` runs
- **THEN** it answers `b`

#### Scenario: Numbers that leave a gap

- **WHEN** `Regex.Split("abc", "(?<2>b)")` runs
- **THEN** it answers `a`, an empty text and `c`, since .NET walks the groups by count and reads each count as a number

### Requirement: A match is told by its type

A type test, a cast, `OfType` and an annotation over `Regex`, `Match`, `Group`, `Capture`, `MatchCollection` and
`GroupCollection` SHALL ask for the runtime's class of that type, which the module imports.

#### Scenario: The matches of a collection

- **WHEN** `Regex.Matches("a1b2", @"\d").OfType<Match>().Count()` runs
- **THEN** it answers `2`

#### Scenario: A match held as an object

- **WHEN** an `object` holding a `Match` is tested with `is Group`
- **THEN** it answers `True`, since a match is a group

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
