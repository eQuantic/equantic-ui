## ADDED Requirements

### Requirement: A field's node says where its selection stands

`SemanticNode.Selection` SHALL hold where the selection stands in the node's `Value`, in UTF-16 code units, its two ends equal for a caret. A code surface's node SHALL carry its model's `Reading` anchor and focus. The node of the text field being edited SHALL carry the host's anchor and caret. Every other node, a text field nobody is editing included, SHALL carry none. A password field's value SHALL be one dot for each UTF-16 code unit of its text, the dots it draws, and never the text.

#### Scenario: A field the keyboard landed in

- **WHEN** a host lands on a text field holding "Ada", presses Home, and extends the selection twice with Shift and the right arrow
- **THEN** the field's node says a selection from 0 to 2, and another field on the page says none

#### Scenario: A code surface

- **WHEN** a code surface is drawn
- **THEN** its node's selection is its model's `Reading` anchor and focus

#### Scenario: A password field

- **WHEN** a password field holds a six-letter secret, and the keyboard lands in it and moves one character back
- **THEN** its node's value is six dots, and its selection a caret at 5

### Requirement: Narrator reads a field's caret through UI Automation's text pattern

On Windows, a text field, an editable combobox and a code field SHALL offer UI Automation's `Text` pattern.

- Its document range SHALL be the node's value, and its selection one range at the node's selection, or none when the node has none.
- A range SHALL expand and move by character, as a grapheme, by word, line and paragraph, at the text's line breaks, and by document.
- Selecting a range SHALL move the field's selection through the host.
- The bridge SHALL raise `TextSelectionChanged` when a field's selection changes and `TextChanged` when its text does.

#### Scenario: A client reads the caret and moves it

- **WHEN** a UI Automation client puts the keyboard on a field holding "Ada", reads its selection, moves that range one character back, grows it to the character, and selects it
- **THEN** the selection was a range of nothing at the end of the text, the grown range reads "a", and the next frame's selection reads "a"

#### Scenario: The caret moves

- **WHEN** the caret of a field a client holds moves one character and the frame draws
- **THEN** the bridge raises `TextSelectionChanged` on the field's element, and no property-changed event
