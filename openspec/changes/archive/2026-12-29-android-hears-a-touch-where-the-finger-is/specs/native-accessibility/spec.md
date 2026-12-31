# native-accessibility

## ADDED Requirements

### Requirement: A screen reader on Android reads the screen as it is

The Android shell SHALL answer a screen reader's questions from the screen of the last frame drawn, whether or not a
reader was listening when it was drawn. A frame drawn while none listens SHALL NOT walk the screen's semantics.

#### Scenario: A reader turned on again

- **WHEN** a reader reads a form, stops listening, the phone is turned on its side, and a reader asks again
- **THEN** each field and button is told where it stands now

#### Scenario: Many questions between two frames

- **WHEN** a reader asks for every node of a screen, one at a time, with no frame drawn between
- **THEN** the screen's semantics are walked once
