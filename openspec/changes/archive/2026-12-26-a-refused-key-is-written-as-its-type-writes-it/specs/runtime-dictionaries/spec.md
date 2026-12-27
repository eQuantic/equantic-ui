## ADDED Requirements

### Requirement: A refused key is written as its type writes it

The words a dictionary refuses a key with, one already there and one that is not, SHALL hold the key as .NET's `ToString` writes it
in the culture in force, whatever the browser holds it as: an enum by its member's name, a tuple between parentheses with each
element so written, a number and a date in the culture. The value a `SortedDictionary` names beside the key SHALL be written so
too. This SHALL hold for a dictionary built by a construction, an initializer or `ToDictionary`, and for one that crossed from the
server.

#### Scenario: A tuple's key

- **WHEN** browser-side code adds `(1, 2)` twice to a `Dictionary<(int, int), int>`
- **THEN** the second `Add` throws "An item with the same key has already been added. Key: (1, 2)", as in .NET

#### Scenario: An enum's key that is not there

- **WHEN** browser-side code reads `Hue.DeepBlue` from an empty `Dictionary<Hue, int>`
- **THEN** it throws "The given key 'DeepBlue' was not present in the dictionary.", as in .NET

#### Scenario: A sorted dictionary's pair

- **WHEN** browser-side code adds `(1, 2)` with the value `(1, 2)` twice to a `SortedDictionary<(int, int), (int, int)>`
- **THEN** the second `Add` names `[(1, 2), (1, 2)]`, as in .NET

#### Scenario: Another culture

- **WHEN** the page is in Portuguese and a `Dictionary<double, int>` built by `ToDictionary` is handed `0.1` twice
- **THEN** the message ends in `Key: 0,1`, as in .NET
