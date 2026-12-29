## ADDED Requirements

### Requirement: Typing goes on in the field that takes the place of another

The focus SHALL be the node's and not the control's. When the field somebody is typing in leaves the tree and the same node owns
another field in its place, that field SHALL have the focus, with the caret and the selection where they were, on the web and on
Photon, and no node SHALL hear that the focus left. It applies when each of the two is its node's only stop, takes text, and may
take the focus. What a node asked for in the same write, and a modal layer that opened in it, SHALL win over it.

#### Scenario: A field given more lines while somebody types in it

- **WHEN** a character typed in the middle of a `TextInput` makes the app give it three lines where it had one
- **THEN** the characters typed next go on at the caret, and `onFocusChange` is not called

#### Scenario: A field gone from between others of its node

- **WHEN** a node stands around two fields and the focused one is removed
- **THEN** nothing has the focus
