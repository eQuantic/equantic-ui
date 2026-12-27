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
