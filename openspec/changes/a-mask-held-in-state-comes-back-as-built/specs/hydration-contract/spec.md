## ADDED Requirements

### Requirement: A vocabulary value crosses with what it was built with, as an app's build reads it

A get-only member of a value that crosses SHALL be data when the value stores it or when the widest public
constructor of the type the value is built as is handed it by name and type, inherited members included. The answer
SHALL be the same whether the build reads the vocabulary from its reference assembly, as an app's build does, or from
its implementation.

#### Scenario: A mask held in a page's state

- **WHEN** a page's state holds a `RadialOpacityGradient` built with a stop at 0.35, and the page is served and
  hydrated, read from the reference assembly as an app's build reads it
- **THEN** the stop's offset in the browser is the single 0.35f, and `Stops[0].Offset == 0.35f` answers true there
  as on the server

#### Scenario: The vocabulary from both assemblies

- **WHEN** every concrete public type of the vocabulary is described for hydration from its reference assembly and
  from its implementation
- **THEN** the two descriptions are the same

#### Scenario: A closed hierarchy's abstract base

- **WHEN** a field is declared as `OpacityGradient` and holds a radial mask
- **THEN** the base's own entry holds only what the base stores, and the radial kind's entry carries its stops
