## MODIFIED Requirements

### Requirement: A commit character accepts first

A character the selected entry commits on SHALL accept it and then be typed after it. With no word typed, only an entry its
provider preselected, or one a key or the pointer moved to, SHALL be accepted by a character: the list's first is selected because it is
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

#### Scenario: An entry the pointer selected

- **WHEN** `a.` opens a list, the pointer selects an entry that commits on `.`, and `.` is typed
- **THEN** that entry is accepted, with the dot after it, as it is when an arrow selected it

## ADDED Requirements

### Requirement: An entry whose text its provider says late is written whole

An item that says it is written once resolved SHALL NOT be written before its provider resolved it. Accepted before that, it
SHALL be written when the answer arrives, as one step, and the session SHALL say so to the view, whose app hears of the edit. A
text typed, another entry selected or the list closed meanwhile SHALL leave it unwritten. A failed answer SHALL write nothing,
and accepting the entry again SHALL ask again. No character SHALL accept such an entry before it is resolved.

#### Scenario: Enter before the answer

- **WHEN** Enter is pressed on an entry still being resolved, and its provider then answers with the text it writes
- **THEN** the word is replaced by that text once, and one undo gives the word back

#### Scenario: The person goes on

- **WHEN** Enter is pressed on an entry still being resolved, and a letter is typed, an arrow or the pointer selects another, or
  Escape closes the list before the answer arrives
- **THEN** the answer writes nothing
