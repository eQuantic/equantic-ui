## ADDED Requirements

### Requirement: A line longer than its field stands where it was

On Photon, while an entry of one line is edited, a text longer than the entry SHALL move by the least that shows the caret, and SHALL stand still
while the caret moves inside what is shown. A press and a drag SHALL find the character drawn under the pointer. An entry nobody edits SHALL show the start of its text.

#### Scenario: A press on a line that is slid

- **WHEN** the caret stands at the end of a text twice as wide as its entry, and the left edge of the entry is pressed
- **THEN** the caret stands at the first character drawn, which is not the first of the text, and the text does not move

#### Scenario: Back by one character

- **WHEN** the left arrow is pressed with the caret at the end of the same text
- **THEN** the caret moves left by one character and the text stands still

### Requirement: An obscured entry says nothing of its words

On Photon a double click on an obscured entry SHALL select all of it.

#### Scenario: A double click on a password

- **WHEN** an obscured entry that holds "correct horse" is double clicked on its first dots
- **THEN** all thirteen characters are selected
