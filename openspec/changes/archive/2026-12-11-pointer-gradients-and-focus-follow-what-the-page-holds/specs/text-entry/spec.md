## ADDED Requirements

### Requirement: An entry forgets a press when the keyboard leaves it

An entry that selects its text as it takes the keyboard SHALL forget a press when the focus leaves it, so the keyboard
bringing the focus back selects all, whatever was pressed while it held the focus. It SHALL tell the page the focus left
only when the page asked to hear it.

#### Scenario: Tab returns after a press made while focused

- **WHEN** an entry that selects on focus is pressed while it holds the focus, the focus leaves, and Tab brings it back
- **THEN** the entry selects all its text
