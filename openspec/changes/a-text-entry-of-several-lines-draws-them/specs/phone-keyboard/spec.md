## ADDED Requirements

### Requirement: A finger on a field of several lines may be there to scroll

On Photon a finger that presses a field of several lines SHALL put the caret under it and open the keyboard when it lifts, and
only if it did not go past the slop in any direction. One that did SHALL scroll the field, or the scroll view around it where
the field has nowhere to go that way, and SHALL be no tap, whether anything scrolled under it or not. A keyboard that repeats
the state it was told, as one does to end its composition when a finger lifts, SHALL move neither the field nor its caret.

#### Scenario: A scroll that begins on the text

- **WHEN** a finger goes down on a field that holds more than its lines, moves up and lifts
- **THEN** the field scrolled, and the keyboard is not open

#### Scenario: The keyboard speaks after the finger

- **WHEN** a finger scrolled the field away from its caret, and the keyboard then ends its composition with the text and the
  selection the field holds
- **THEN** the field stays where the finger left it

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

### Requirement: An attached keyboard walks the lines Photon drew

With a keyboard attached to a phone, the up and the down arrow, Home and End in a field of several lines SHALL be the host's,
which knows where its lines are, and SHALL NOT be read by the platform's own text view. In a composition, and with ⌥ on an
iPhone, they SHALL stay the platform's.

#### Scenario: Two lines up on an iPhone

- **WHEN** the caret stands at the end of the twelfth line and the up arrow of an attached keyboard is pressed twice
- **THEN** the caret stands on the tenth line, at the column it had

### Requirement: The keyboard hears that a field took more lines

A field that grows from one line to several, or back, while it is edited SHALL start the keyboard over, whose key for one line
submits and for several writes a line.

#### Scenario: A summary that takes three lines once it is long

- **WHEN** a field of one line is given three while its keyboard is open
- **THEN** the session reports `Retargeted` after the next frame, and nothing after it
