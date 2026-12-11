## ADDED Requirements

### Requirement: TalkBack hears a field's caret and its edits

The Android bridge SHALL set a field's text selection from the node's selection, and SHALL mark a field a person types into, and that is not disabled, as editable. After a frame that changed the semantics tree, it SHALL report, for each field found again by its id:

- a text-changed event when the field's value changed, with the value before, where the change starts, and how many code units went and came, never splitting a surrogate pair. A code field's value is a window of lines that slides as its caret moves between them, so for a code field the event SHALL be reported only when the change ends where the caret now stands;
- a selection-changed event when the field's selection moved, with its two ends and the value's length.

#### Scenario: Typing into a field and moving its caret

- **WHEN** a person lands in a field holding "Ada", types "m", and presses the left arrow twice, while an accessibility service listens
- **THEN** the service receives a selection change to 3–3, then a text change from "Ada" starting at 3 with one code unit added and none removed, then a selection change to 4–4, then 3–3, then 2–2

#### Scenario: A code field's window slides

- **WHEN** the caret of a code field moves to another line and the lines it hands a reader lose the first and gain one after the last
- **THEN** no text-changed event is reported, and the selection-changed event is

#### Scenario: An emoji replaced by another

- **WHEN** a field's text goes from "a😀b" to "a😁b"
- **THEN** the change starts at 1, and two code units go and two come
