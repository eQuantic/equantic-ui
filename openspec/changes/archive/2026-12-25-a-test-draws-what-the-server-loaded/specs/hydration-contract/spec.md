# Delta

## ADDED Requirements

### Requirement: The manifest names what a component's parent hands it

For each component whose members the hydration manifest carries, the manifest SHALL name every member its parent hands it,
by the rule eqc writes the component's twin with ("What the server loaded stays with its component"). Each SHALL be named
by the component, the type that declares the member and the member as C# declares it. A member that never crosses SHALL be
named too, since its instance tells it, and the server SHALL send nothing for it. A member a base of another project
declares SHALL be left out, however that project reaches the build, as it is left out of what crosses.

An assembly with a component that prefetches SHALL say that its manifest was written, even where it names nothing, so that
a component it names nothing of is told from one that no build described.

#### Scenario: A title kept in a field of the component's own

- **WHEN** a component that loads takes `Title` through a property whose setter trims it into `_title`, and its
  constructor takes nothing
- **THEN** the manifest names `_title` as handed, as the twin does, and names no member the prefetch alone writes

#### Scenario: A row on another project's base

- **WHEN** a component that loads derives from a class of a referenced project, which declares a `Symbol` a parent sets,
  and the project is passed once as metadata and once as a compilation reference
- **THEN** both runs write the same manifest, which names the component's own `market` and not `Symbol`

#### Scenario: A member the component starts by itself

- **WHEN** the constructor of a component that loads takes `symbol`, and a field of it starts from `Guid.NewGuid()`
- **THEN** the manifest names the symbol's field alone

#### Scenario: A component with nothing of its own

- **WHEN** a component that loads declares no member, over a base of another project that holds what it loads
- **THEN** the assembly says its manifest was written, and names no member of the component
