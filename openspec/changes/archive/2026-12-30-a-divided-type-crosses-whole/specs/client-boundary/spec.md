## ADDED Requirements

### Requirement: A partial member .NET's own generator writes stays on the server

A `partial` method or property marked `[GeneratedRegex]`, `[LoggerMessage]` or `[LibraryImport]` SHALL be in no module, and the build SHALL say
nothing of it where it is declared, whatever type declares it. Client code that names one SHALL fail the build with EQ2010 at that place,
naming the member and the attribute.

#### Scenario: A pattern a Server Action reads

- **WHEN** a page declares `[GeneratedRegex(@"\d+")] private static partial Regex Digits();` and only a `[ServerAction]` of it calls `Digits()`
- **THEN** the build succeeds with nothing said, and the page's module holds no `digits`

#### Scenario: A pattern the page reads

- **WHEN** the same page's `Build` calls `Digits().IsMatch("7")`
- **THEN** the build fails with EQ2010 at the call, and the message says to write `new Regex(…)` in client code
