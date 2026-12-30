## MODIFIED Requirements

### Requirement: A server-only override of what the runtime calls is refused where it is declared

A `[ServerOnly]` override of `ToString`, `Equals(object)` or `GetHashCode`, and a `[ServerOnly]` `PrintMembers` a record declares, on a type that crosses SHALL fail
the build with EQ2010 where it is declared: the runtime calls those on its own, for text and for equality,
and no twin holds it. A type that does not cross, and an overload of those names, SHALL build.

#### Scenario: A value shown in a page

- **WHEN** a class, a record or a struct overrides `ToString` with a `[ServerOnly]` method, and a page shows
  `$"{value}"`
- **THEN** the build fails with one EQ2010 at the override, where the browser printed the type's name or its
  synthesized text

#### Scenario: A record's own PrintMembers

- **WHEN** a record that crosses declares `[ServerOnly] private bool PrintMembers(StringBuilder builder)`
- **THEN** the build fails with one EQ2010 at it, naming `Receipt.PrintMembers`

#### Scenario: A type that stays on the server

- **WHEN** the type carrying the override is itself `[ServerOnly]`
- **THEN** it builds

#### Scenario: An overload

- **WHEN** a `[ServerOnly]` `ToString(string)` sits on a type that crosses
- **THEN** it builds, since nothing but the code calls it
