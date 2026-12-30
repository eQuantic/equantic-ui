## ADDED Requirements

### Requirement: A finger on a field of several lines may be there to scroll

On Photon a finger that presses a field of several lines SHALL put the caret under it and open the keyboard when it lifts, and
only if it did not move far enough to scroll. One that moved SHALL scroll the field, or the scroll view around it where the
field has nowhere to go that way.

#### Scenario: A scroll that begins on the text

- **WHEN** a finger goes down on a field that holds more than its lines, moves up and lifts
- **THEN** the field scrolled, and the keyboard is not open

#### Scenario: A tap

- **WHEN** a finger goes down on the second line and lifts there
- **THEN** the caret stands on the second line under it, and the keyboard opens

### Requirement: The line being typed stays above the keyboard

When the caret of a field of several lines moves, or the room above the keyboard shrinks, what scrolls around the field SHALL
bring the caret's line into view, and a screen the host lifts SHALL be lifted enough to show it, where the whole field does not
fit above the keyboard.

#### Scenario: A field taller than what is left

- **WHEN** a field of ten lines is edited on a page with room for four, and the caret goes to its last line
- **THEN** the last line is drawn in the room there is

### Requirement: An action key submits a field of several lines

The action key of a phone's keyboard, where it shows one beside Enter, SHALL submit a field of several lines and end the edit, as
it does a field of one, and SHALL write nothing.

#### Scenario: A keyboard with both keys

- **WHEN** the action key is pressed in a field of three lines that holds "One"
- **THEN** `onSubmit` is called once, the field still holds "One", and the session reports `Ended` after the next frame
