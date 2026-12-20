## ADDED Requirements

### Requirement: A method group of a call lowered by its type argument is the delegate its call is

A method group of a method whose call the build lowers with what its type argument names, a read of a
theme's value (`Value<T>`, `Get<T>`) and a lookup of an inherited value (`DependOn<T>`, `Find<T>`),
SHALL be the delegate its call is: the call as the build translates it, made when the delegate is
called, on the receiver read once when the delegate was made. Where the call is refused, the group
SHALL be refused with the call's diagnostic, reported where the group is written.

#### Scenario: A group of a theme's read

- **WHEN** `Func<Inks> read = context.Theme.Value<Inks>` is made and called
- **THEN** the browser's call carries the record's full name and its twin, and answers what
  `context.Theme.Value<Inks>()` answers

#### Scenario: A group of an inherited lookup

- **WHEN** `Func<Theme?> scope = context.Find<Theme>` is made and called under a `Theme`
- **THEN** it answers that `Theme` in the browser, where it answered nothing: the call it made named
  no twin

#### Scenario: A group whose call is refused

- **WHEN** `Func<Tints> read = context.Theme.Value<Tints>` is made over a record of a package that
  carries no sources
- **THEN** the build fails with EQ2020 at the group
