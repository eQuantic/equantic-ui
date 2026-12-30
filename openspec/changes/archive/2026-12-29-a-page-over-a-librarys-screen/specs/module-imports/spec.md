## ADDED Requirements

### Requirement: A module imports the type of a value it inherits

A page's module says what each value it carries is made of, and SHALL import the module of every type it says so of,
whatever holds the value: the page, or a base of it in another file, in a project the app references or in a package that
ships its sources, in a member the page can name or in a private one. A type only the code of the base names SHALL NOT be
an import of the page's.

#### Scenario: A screen of a library

- **WHEN** `Home` of the app derives from `Screen` of a library, which loads a record `Entry` of that library into a private
  field, and nothing in `Home` names `Entry`
- **THEN** the module of `Home` imports `./Entry`, and the page hydrates with the entry the server loaded

#### Scenario: The value in a list

- **WHEN** the field is a `List<Entry>` or a `Dictionary<string, Entry[]>`
- **THEN** the module of `Home` imports `./Entry`

#### Scenario: A record the library takes from another project

- **WHEN** `Entry` is declared by a project the library references, or by a package that ships its sources
- **THEN** the module of `Home` imports `./Entry`

#### Scenario: A type the base uses and the page does not carry

- **WHEN** the base's `Build` makes a `Label` of the library and holds none
- **THEN** the module of `Screen` imports `./Label`, and the module of `Home` does not
