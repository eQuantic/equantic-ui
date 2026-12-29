## ADDED Requirements

### Requirement: What a tuple holds is validated as what a list holds

The endpoint SHALL validate what a value tuple or a `KeyValuePair` holds, wherever a list's elements are validated, and SHALL name each item in
the error's path as .NET names it: `Item1`, `Item2`, `Key`, `Value`. A dictionary, a class of the app's that is one included, SHALL NOT be entered.

#### Scenario: A model in a tuple

- **WHEN** an action takes a `(Item What, int To)`, where `Item` has a `[Required] Name`, and is called with an empty name
- **THEN** the action does not run, and the refusal names `Item1.Name`
