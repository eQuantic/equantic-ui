## ADDED Requirements

### Requirement: The server declares a text entry's typing to the parity fixture

The web realizer's lowering of a text entry that takes text SHALL declare its `input` event with nothing to run, as it declares every event only the browser dispatches, so the component parity fixture lists it and its TypeScript twin must wire it.

#### Scenario: A field that takes text

- **WHEN** the parity fixture lowers a `TextInput` with a change callback
- **THEN** its entry's events list `input` on the server's tree and on the twin's

#### Scenario: The twin stops wiring typing

- **WHEN** the twin's lowering of a text entry no longer binds `input`
- **THEN** the component parity spec fails for that field
