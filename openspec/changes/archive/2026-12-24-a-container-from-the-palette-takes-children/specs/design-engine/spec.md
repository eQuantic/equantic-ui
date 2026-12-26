## ADDED Requirements

### Requirement: A container the palette offers takes children at once

The call the palette offers for a component SHALL write each list of components its factory takes, empty and by its name,
whether the factory requires it or not. The lists SHALL be read from the factory's signature, for the framework's components
and the app's own alike. A list of data, and a parameter that is not a list, SHALL be written only when the factory requires
it. An edit SHALL still refuse to add a list to a call that was written without one, and say so.

#### Scenario: A child goes into a container that was just added

- **WHEN** the palette's entry for `Column` is inserted into a screen, and a child is inserted into it
- **THEN** both edits are applied, and the file compiles

#### Scenario: A component of the app's own takes a list

- **WHEN** a component of the app takes `IReadOnlyList<VisualNode>? footer`, and the palette is asked for
- **THEN** its entry writes `footer: []`

#### Scenario: A component requires its list

- **WHEN** a component's factory requires a list of components
- **THEN** the palette offers it, with the list written empty

#### Scenario: A callback answers a component

- **WHEN** a factory takes an optional `Func<VisualNode>`
- **THEN** the entry leaves it out

#### Scenario: A person wrote the container without a list

- **WHEN** a child is inserted into `Row(gap: Space.S2)`
- **THEN** the edit is refused, and the reason says that the container was called without a children list
