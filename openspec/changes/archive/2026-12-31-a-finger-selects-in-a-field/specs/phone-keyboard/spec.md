## RENAMED Requirements

- FROM: `### Requirement: A finger on a field of several lines may be there to scroll`
- TO: `### Requirement: A finger on a field may be there to scroll`

## MODIFIED Requirements

### Requirement: What is typed around a tap on Android reaches its field

While a keyboard is connected to something being edited, the Android shell SHALL answer a finger that lands or lifts after every
edit the keyboard sent before that moment, and before every edit it sent after it. When a touch moves the caret to a field, what the
keyboard types until it hears of that field SHALL be typed there, at its caret, and a change the keyboard makes to what it typed
since the touch SHALL be made there too. What is selected in the first field SHALL be typed in no other. When that typing rewrote a composition the touch cut, the characters that stand where the
composition stood SHALL be the first field's, and what follows them the other's. An edit that changes what the keyboard had before
the touch SHALL change neither field, and SHALL start the keyboard over.

The shell SHALL start the keyboard over on the field pressed without waiting for a frame. When the touch was answered more than 50 ms
after it was made, or the keyboard typed since, and the field takes ordinary text of the same kind and hides none of it, the shell
SHALL wait until nothing was typed for 400 ms. The closing of the keyboard SHALL stay with the frame.

#### Scenario: Letters typed just before the tap

- **WHEN** "abcdef" is typed in a field while the app is slow to draw, and another field is tapped before the app read "bcdef"
- **THEN** the first field holds "abcdef", and the second holds none of it

#### Scenario: Letters typed just after the tap

- **WHEN** the other field is tapped and "second" is typed at once, the app still drawing
- **THEN** the second field holds "second", and the first holds what it held

#### Scenario: Typing that goes on while the keyboard would start over

- **WHEN** a tap on another field is answered 600 ms late, and the letters of "second" go on arriving after that
- **THEN** the second field holds "second", and the keyboard starts over on it once the typing pauses

#### Scenario: A password field pressed late

- **WHEN** a tap on a field that hides what is typed is answered 600 ms late
- **THEN** the keyboard starts over on it as soon as what it had typed is read

#### Scenario: A finger that stays down while a frame is drawn

- **WHEN** the same is typed, and a frame is drawn after the finger landed on a field of one line and before it lifts
- **THEN** each field holds what was typed in it

#### Scenario: A composition cut by the tap

- **WHEN** "かｎ" is being composed in a field, another field is tapped, and the keyboard's composition becomes "かなか"
- **THEN** the first field holds "かな" and the second "か"

#### Scenario: Two fields tapped while a frame is drawn

- **WHEN** a second field is tapped and "ab" is typed, and a third is tapped and "cd" is typed, all in one frame
- **THEN** the second field holds "ab" and the third holds "cd"

#### Scenario: Another place in the same field

- **WHEN** "abcdef" is typed in a field, the start of it is tapped and "xy" is typed, all in one frame
- **THEN** the field holds "xyabcdef"

#### Scenario: A button that sends what was typed

- **WHEN** "abcdef" is typed in a field while the app is slow to draw, and a button that sends the field's text is tapped
- **THEN** the button's handler reads "abcdef"

#### Scenario: The field that was left, tapped again

- **WHEN** another field is tapped and "ab" is typed, and the first is tapped and "cd" is typed, all in one frame
- **THEN** the other field holds "ab", and the first holds what it held with "cd" typed at its caret

#### Scenario: A word selected in the field before

- **WHEN** "it" of "send it today" is selected with a finger, and another field is tapped with nothing typed
- **THEN** the other field holds what it held, and the first holds "send it today"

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
