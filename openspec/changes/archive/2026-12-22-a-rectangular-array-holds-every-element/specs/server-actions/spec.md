# server-actions

## ADDED Requirements

### Requirement: A Server Action takes and answers a rectangular array

A Server Action SHALL take a rectangular array as a parameter and answer one, each as its lengths beside its elements.
A payload whose lengths are not the parameter's rank, are not lengths .NET can create, or do not count the elements sent
SHALL be refused as one that cannot be read, before an array of the size it names is created.

#### Scenario: An action that turns a grid

- **WHEN** a page calls an action that takes an `int[,]` and answers it with its rows and columns exchanged
- **THEN** the action reads the elements at their places, and the page's code reads the answer as an `int[,]`

#### Scenario: Lengths that do not count what was sent

- **WHEN** a request sends `{"lengths":[2147483647,2147483647],"items":[]}` for an `int[,]`
- **THEN** it is refused as a payload that cannot be read, and no array is created
