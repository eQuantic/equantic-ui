## MODIFIED Requirements

### Requirement: A commit character accepts first

A character the selected entry commits on SHALL accept it and then be typed after it. With no word typed, only an entry its
provider preselected, or one an arrow moved to, SHALL be accepted by a character: the list's first is selected because it is
first. An input method's composition SHALL come out of the document before the entry is accepted.

#### Scenario: A dot after a class

- **WHEN** `Con` is typed, the list selects `Console`, which commits on `.`, and `.` is typed
- **THEN** the text reads `Console.`

#### Scenario: A dot an input method commits

- **WHEN** `Con` is typed, an input method composes `s` after it and commits `.`
- **THEN** the text reads `Console.`

#### Scenario: A range

- **WHEN** `a.` opens a list whose entries commit on `.`, and `.` is typed
- **THEN** the text reads `a..`

#### Scenario: What the place expects

- **WHEN** a list opens with no word typed on an entry its provider preselected, which commits on `.`, and `.` is typed
- **THEN** the entry is accepted, with the dot after it
