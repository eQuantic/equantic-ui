## ADDED Requirements

### Requirement: A shortcut may belong to one keyboard tradition

A `Shortcut` given a `KeyboardConvention` SHALL answer only where the host's keyboard is of that convention, and
elsewhere SHALL leave the key to whatever else would take it. One given none SHALL answer everywhere, as before.

#### Scenario: One command, two chords

- **WHEN** a screen binds ⌥⌘F for Apple's convention and Ctrl+H for the standard one, and Ctrl+H is pressed on
  each
- **THEN** the standard host runs it and Apple's leaves the key alone
