## ADDED Requirements

### Requirement: A module imports each semantic it calls by its own name

A module the build writes SHALL import each .NET semantic its text calls under the semantic's own name, from the module of the
runtime's set that exports it, and SHALL import no object that holds the others. A name no module of the set exports SHALL
fail the build, naming it.

#### Scenario: A page that parses an integer

- **WHEN** a page calls `int.Parse(text)` and nothing else of .NET's semantics
- **THEN** its module imports that one name, and no other semantic

#### Scenario: A module that calls none

- **WHEN** a page's code calls no semantic
- **THEN** its module imports none

## MODIFIED Requirements

### Requirement: Every module imports the runtime's helpers where its text names them

Every module the build writes, a component's, a class's, a static class's, a record's and a struct's, SHALL import each
of the runtime's semantics its emitted text names, whichever strategy wrote the name, and only those. No strategy SHALL
register one: the text is what decides the import.

#### Scenario: A static class whose one runtime call is an escape

- **WHEN** an app's static class declares `Pay(string order) => $"{Checkout}?order={Uri.EscapeDataString(order)}"`,
  and a component calls it
- **THEN** the class's module imports `$eq$uri$escapeData` from the runtime, and the call answers as .NET's does, with
  type annotations on and off; it wrote the call with no import, and threw a ReferenceError the first time the method ran

#### Scenario: A name inside a text

- **WHEN** a page writes the string `"$eq$equals"` and calls no semantic
- **THEN** its module imports none
