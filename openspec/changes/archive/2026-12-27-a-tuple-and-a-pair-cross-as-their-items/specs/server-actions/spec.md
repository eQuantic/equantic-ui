## ADDED Requirements

### Requirement: A Server Action takes and answers a tuple and a pair

A Server Action SHALL take a value tuple or a `KeyValuePair` as a parameter, alone or in a collection, where it may take each type they hold,
and SHALL answer one. An array that has not the tuple's items, or a value that is no array, SHALL be refused as one that cannot be read. A
tuple that holds a type an action may not take SHALL be refused as that type is.

#### Scenario: An action that takes and answers them

- **WHEN** a page calls `Traded((string Word, long ID) asked, List<KeyValuePair<string, decimal>> offers)`, which answers a
  `(long Total, KeyValuePair<string, decimal> Best)`
- **THEN** the action reads each item as its type, and the page reads `Total` as a long and `Best.Value` as a decimal

#### Scenario: An array of another length

- **WHEN** a request sends `[1]` for an `(int, string)`
- **THEN** it is refused as a payload that cannot be read
