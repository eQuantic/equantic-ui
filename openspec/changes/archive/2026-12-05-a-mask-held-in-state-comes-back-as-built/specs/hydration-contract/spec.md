## ADDED Requirements

### Requirement: A vocabulary value crosses with what it was built with, as an app's build reads it

A get-only member of a value that crosses SHALL be data when the value stores it or when the widest constructor of
the type the value is built as, or of the type that declares it, is handed it by name and type, counting only the
constructors every build sees: all of a type in source, the public ones of a type read from metadata. The answer SHALL
be the same whether the build reads the vocabulary from its reference assembly, as an app's build does, or from its
implementation.

#### Scenario: A mask held in a page's state

- **WHEN** a page's state holds a `RadialOpacityGradient` built with a stop at 0.35, and the page is served and
  hydrated, read from the reference assembly as an app's build reads it
- **THEN** the stop's offset in the browser is the single 0.35f, and `Stops[0].Offset == 0.35f` answers true there
  as on the server

#### Scenario: The vocabulary from both assemblies

- **WHEN** every concrete public type of the vocabulary is described for hydration from its reference assembly and
  from its implementation
- **THEN** the two descriptions are the same

#### Scenario: A closed hierarchy's base read from metadata

- **WHEN** a field is declared as `OpacityGradient`, whose only constructor is `private protected`, and holds a
  radial mask
- **THEN** the base's own entry holds only what the base stores, and the radial kind's entry carries its stops

#### Scenario: An abstract record in source

- **WHEN** an app's abstract record stores a float handed to its protected constructor behind a computed get-only
  member, and a value of a record deriving from it crosses
- **THEN** the member is data, and crosses as a single
