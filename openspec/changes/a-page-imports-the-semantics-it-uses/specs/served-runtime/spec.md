## ADDED Requirements

### Requirement: A .NET semantic reaches a page that uses it

The helpers that give transpiled code .NET's behaviour SHALL be modules of the runtime's set, and the core SHALL hold one only
when a module of the core calls it. A page SHALL download the semantics its code calls and the types its state hydrates, and
the developer SHALL write nothing for it.

#### Scenario: A page with no date and no decimal

- **WHEN** a page's code formats no date and its state holds no decimal, and its module graph is read from the build
- **THEN** neither the date module, nor the calendar, nor the decimal is in it or in the core

#### Scenario: A page whose state holds a date

- **WHEN** a page has a `DateTime` field the server fills
- **THEN** its module imports the date's restorer, and the hydrated field answers `Year` as .NET does

#### Scenario: A date held as an object

- **WHEN** a page interpolates a field typed `object` that holds a `DateTime`
- **THEN** the text is the one .NET writes, in the page's culture
