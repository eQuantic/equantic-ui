# touch-selection Specification

## Purpose
How a finger selects the text of a field in a Photon app: the word a hold or a second touch takes, the handles that move the ends
and the caret, and the platform's own menu, whose commands the host decides and the shell shows in the language of the phone.

## Requirements

### Requirement: A finger held on a field takes the word under it

On Photon a finger that stays still on a field for 500 ms SHALL take the word under it and begin the edit, and a finger that then
moves on SHALL take the words up to where it is. A word SHALL hold no part of an emoji that stands beside it.
Where no word is under it the caret SHALL go there with nothing selected. A second touch
at the same place, soon after the first, SHALL take the word there, and a third SHALL take the whole text. A touch that scrolled, held or was taken
away SHALL not count as the first of them, nor for a code editor, whatever the platform counts. An obscured field SHALL be taken whole by any of the
three, and by a double click, so that nothing tells where its words end. A disabled field SHALL take none.

#### Scenario: A finger held on a word

- **WHEN** a finger is held on "brown" in a field that holds "The quick brown fox", and frames go by for 500 ms
- **THEN** "brown" is selected with the finger still down

#### Scenario: A finger that moves on after the hold

- **WHEN** the finger that took "brown" moves over "fox"
- **THEN** "brown fox" is selected, and back over "quick" it is "quick brown"

#### Scenario: Two quick touches

- **WHEN** a second touch lands on "quick" soon after the first and lifts
- **THEN** "quick" is selected

#### Scenario: A touch that stops a scroll

- **WHEN** a finger that began on a field scrolls the page, and a touch the platform counts as the second lands where the first did
- **THEN** it is a tap on what stands there now, and no word is selected

#### Scenario: A field the keyboard lifted between the two touches

- **WHEN** the first touch opens the keyboard, the field is lifted, and the second touch lands where the first did
- **THEN** the word the first touch was on is selected

#### Scenario: An obscured field

- **WHEN** a finger is held on an obscured field that holds "correct horse"
- **THEN** all thirteen characters are selected

### Requirement: The hold shares the finger with the page

A hold SHALL compete in the pointer's gesture arena. Once taken, the press SHALL scroll, drag and sort nothing. A finger that moved past the slop before
the 500 ms SHALL be a scroll or a drag and hold nothing. A control drawn over the field SHALL keep a finger that lands on it.

#### Scenario: A scroll that began on a field of one line

- **WHEN** a finger goes down on a field of one line inside a scroll view, moves up by 60 and stays there
- **THEN** the page scrolled, nothing is selected and the keyboard is not open

#### Scenario: A button over the field

- **WHEN** a finger is held on a button drawn over the end of a field, and lifts
- **THEN** the button is pressed once, and the field is not edited

#### Scenario: A page under a held finger

- **WHEN** a finger took a word by holding and moves up by 60
- **THEN** the selection follows it and the page stays

### Requirement: The ends of a selection and the caret are moved with a finger

A selection a finger made SHALL have a handle at each end, and a finger that lands on one SHALL move that end while the other stays. An
end SHALL not pass the other, and at least one character SHALL stay selected. A caret a finger put SHALL be moved by a finger that lands on it, or on its
handle where the platform draws one, and moves. A finger that misses a handle
by a little, on a control or on another field, SHALL go to that one. The finger SHALL keep its distance to the line it moves. An end SHALL never fall inside a character of two
code units. A finger past the edge of a field of several lines, or of a line longer than its field, SHALL scroll it that way for as long as it stays there. The handles SHALL
be drawn over the page, SHALL not be drawn where the field is scrolled away or covered, and SHALL go when anything but a finger changes the text or the selection.

#### Scenario: The end of a selection

- **WHEN** "quick" is selected in "The quick brown fox", and the handle at its end is dragged over the end of "brown"
- **THEN** "quick brown" is selected

#### Scenario: An end that meets the other

- **WHEN** the handle at the end of "quick" is dragged to the start of the text
- **THEN** "q" is selected

#### Scenario: An end after spaces

- **WHEN** the end of a selection stands after spaces that hang past the edge of a wrapped line
- **THEN** its handle is at that edge, where the caret is, and a finger moves it from there

#### Scenario: Below the last line shown

- **WHEN** a field of four lines holds twelve, a word of the first is selected, and the handle at its end is held under the field
- **THEN** the field scrolls line by line and the selection grows to the end of the text

#### Scenario: Typing over it

- **WHEN** a letter is typed over a selection that has handles
- **THEN** the letter takes its place and the next frame draws no handle

### Requirement: The platform's menu offers what can be done with the text

When a finger that took a word, moved an end or moved the caret lifts, the host SHALL say that a menu stands over the selection, or over the caret, with the commands that have something to do. So
SHALL a tap on the caret of the field being edited, on the line it stands on. Cut SHALL need a selection in a field that is neither obscured nor only read. Copy SHALL need a selection in a
field that is not obscured. Paste SHALL need a field that is not only read and a clipboard that holds text, which SHALL be asked without reading it. Select all SHALL need text
that is not all selected. With no command there SHALL be no menu. There SHALL be none while a finger is down, while what it stands over moves, or where a panel covers it. It SHALL close when a command
ran, when the text or the selection changes, when the edit ends and when the platform closed it. Select all SHALL open it again over the whole text, whatever
the platform closes as that command runs. The iOS shell SHALL show
the system's edit menu and the Android shell a floating action mode, each with the platform's own names in the language of the phone.

#### Scenario: A word in a field that is written

- **WHEN** a finger that took a word lifts and the clipboard holds text
- **THEN** the menu offers Cut, Copy, Paste and Select all, over the word

#### Scenario: An empty field

- **WHEN** a finger is held on an empty field and lifts
- **THEN** the menu offers Paste alone when the clipboard holds text, and there is no menu when it holds none

#### Scenario: An obscured field

- **WHEN** a finger is held on an obscured field and lifts, and the clipboard holds text
- **THEN** the menu offers Paste, and neither Cut nor Copy

#### Scenario: A field that is only read

- **WHEN** a finger is held on a word of a field that is only read and lifts
- **THEN** the menu offers Copy and Select all, and neither Cut nor Paste

#### Scenario: The whole text

- **WHEN** Select all is chosen, and the platform then says that it closed the menu it was chosen in
- **THEN** the menu is over the whole text and offers Cut and Copy

#### Scenario: Another app's text on iOS

- **WHEN** text copied in another app is pasted from the menu on the iOS simulator
- **THEN** it is in the field and the system asked nothing

#### Scenario: A phone in Portuguese

- **WHEN** the menu opens on a phone whose language is Portuguese, in an app that says nothing of languages
- **THEN** its commands are in Portuguese

### Requirement: A command of the menu does what its chord does

Cut, Copy, Paste and Select all SHALL do from the menu what they do from a keyboard. A paste and a cut SHALL reach the app through `TextEntry.OnChanged` once each,
a paste SHALL replace the selection, leave the caret after it and be one line in a field of one line, and an edit SHALL reach a phone's keyboard as any edit of the host's does.

#### Scenario: Pasting two lines into a field of one

- **WHEN** "one\ntwo" is pasted from the menu over a selected word
- **THEN** `OnChanged` is called once, the field holds "one two" in place of the word, and the caret is after it

#### Scenario: Cutting

- **WHEN** Cut is chosen with "quick " selected
- **THEN** the clipboard holds "quick ", `OnChanged` is called once without it, and nothing is selected
