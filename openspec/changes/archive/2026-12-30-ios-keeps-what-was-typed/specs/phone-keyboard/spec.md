## ADDED Requirements

### Requirement: What is typed quickly on iOS stays typed

The iOS shell SHALL refuse a correction that would only take back words typed after the one it corrects: an edit that ends at the
caret, with nothing selected and no composition, whose replacement is what the text it replaces already begins with, followed there
by a space and more words. Every other edit up to the caret SHALL stay the keyboard's. When a touch moves the caret to a field, the
shell SHALL move the keyboard to that field without waiting for the next frame, and SHALL leave the closing of the keyboard to the
frame. The letters the keyboard still held when the caret left a field SHALL reach that field, before the next frame is drawn and,
when a finger lifts first, before what the touch does. What the keyboard types while the shell writes a field's state into its
text view SHALL reach that field, at its caret.

#### Scenario: A sentence typed as the keyboard opens

- **WHEN** a field is tapped and "One line and then some more. " is typed at once, and iOS, having corrected "One" to "one", asks to
  put "one" over "one line"
- **THEN** the edit is refused, and the field ends with every word that was typed

#### Scenario: A correction of the word being typed

- **WHEN** iOS asks to put "the" over "teh", or "someone" over "some one"
- **THEN** the correction is made

#### Scenario: A selection replaced

- **WHEN** "one line" is selected and "one" is put in its place
- **THEN** the field holds "one"

#### Scenario: Another field tapped while the app is slow to draw

- **WHEN** a second field is tapped and letters are typed before the next frame
- **THEN** the second field holds them, and the first holds what it held

#### Scenario: Letters typed just before the tap

- **WHEN** "abcdef" is typed in a field while the app is slow to draw, and another field is tapped before iOS handed over "def"
- **THEN** the first field holds "abcdef", and the second holds none of it

#### Scenario: A finger that stays down while a frame is drawn

- **WHEN** the same is typed, and a frame is drawn after the finger landed on a field of one line and before it lifts
- **THEN** the first field holds "abcdef", and the second holds none of it

#### Scenario: The app rewrites what is typed

- **WHEN** the app answers "abc" with "ABC", and "de" is typed while the shell shows it
- **THEN** the app is handed "ABCde"
