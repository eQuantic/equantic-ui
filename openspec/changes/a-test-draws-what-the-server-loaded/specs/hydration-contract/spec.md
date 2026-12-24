# Delta

## ADDED Requirements

### Requirement: The manifest names what a component's parent hands it

For each component whose members the hydration manifest carries, the manifest SHALL name every member its parent hands it,
by the rule eqc writes the component's twin with ("What the server loaded stays with its component"). Each SHALL be named
by the component, the type that declares the member and the member as C# declares it. A member that never crosses SHALL be
named too, since its instance tells it, and the server SHALL send nothing for it.

#### Scenario: A title kept in a field of the component's own

- **WHEN** a component that loads takes `Title` through a property whose setter trims it into `_title`, and its
  constructor takes nothing
- **THEN** the manifest names `_title` as handed, as the twin does, and names no member the prefetch alone writes

#### Scenario: A member the component starts by itself

- **WHEN** the constructor of a component that loads takes `symbol`, and a field of it starts from `Guid.NewGuid()`
- **THEN** the manifest names the symbol's field alone
