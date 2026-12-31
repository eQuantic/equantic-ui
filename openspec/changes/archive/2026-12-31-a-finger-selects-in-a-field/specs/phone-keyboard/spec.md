## RENAMED Requirements

- FROM: `### Requirement: A finger on a field of several lines may be there to scroll`
- TO: `### Requirement: A finger on a field may be there to scroll`

## MODIFIED Requirements

### Requirement: A finger on a field may be there to scroll

On Photon a finger that presses a field SHALL put the caret under it and open the keyboard when it lifts, and
only if it did not go past the slop in any direction. One that did SHALL scroll the field, or the scroll view around it where
the field has nowhere to go that way, and SHALL be no tap, whether anything scrolled under it or not. A keyboard that repeats
the state it was told, as one does to end its composition when a finger lifts, SHALL move neither the field nor its caret.

#### Scenario: A scroll that begins on the text

- **WHEN** a finger goes down on a field that holds more than its lines, moves up and lifts
- **THEN** the field scrolled, and the keyboard is not open

#### Scenario: A scroll that begins on a field of one line

- **WHEN** a finger goes down on a field of one line in a page that scrolls, moves up and lifts
- **THEN** the page scrolled, and the keyboard is not open

#### Scenario: The keyboard speaks after the finger

- **WHEN** a finger scrolled the field away from its caret, and the keyboard then ends its composition with the text and the
  selection the field holds
- **THEN** the field stays where the finger left it

#### Scenario: A tap

- **WHEN** a finger goes down on the second line and lifts there
- **THEN** the caret stands on the second line under it, and the keyboard opens

## ADDED Requirements

### Requirement: The keyboard waits for the finger that selects

An edit that begins under a finger that is still selecting SHALL open the keyboard when that finger lifts, and not before. A keyboard that is open
already SHALL stay open.

#### Scenario: A field near the bottom of the screen

- **WHEN** a finger is held on a field the keyboard would cover, until its word is taken
- **THEN** the session reports `None` while the finger is down, and `Began` after the first frame without it

### Requirement: A field that is only read opens no keyboard

A `TextEntry` whose `ReadOnly` is true SHALL take the caret and a selection, and SHALL open no keyboard on a phone: the session's target SHALL be
`None` while it is edited, and an open keyboard SHALL close when the caret moves to it. The keys of a keyboard attached to the device SHALL go on
reaching the app from there.

#### Scenario: Copying from a field that is only read

- **WHEN** a finger is held on a word of a field that is only read, and lifts
- **THEN** the word is selected and no keyboard opens

#### Scenario: An attached keyboard in a field that is only read

- **WHEN** the caret is in a field that is only read on an iPhone, and ⌘A and then ⌘C are pressed on a keyboard attached to it
- **THEN** the clipboard holds the text of the field, and no keyboard opened on the screen
