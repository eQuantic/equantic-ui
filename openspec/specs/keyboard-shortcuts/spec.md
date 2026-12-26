# keyboard-shortcuts Specification

## Purpose
Which chord a key press reaches: the page-wide `Shortcut`, a subtree's own, and the name every host
gives the key.

## Requirements

### Requirement: A focus-scoped chord answers for its own subtree

A `Shortcut` with `FocusScoped` set SHALL answer only while the keyboard focus is inside its subtree,
on the web and on Photon, and a key that no scope holds SHALL be left to the page, and on the web to
the browser. A `Shortcut` without it SHALL keep answering wherever the focus is.

#### Scenario: Two subtrees claim one chord

- **WHEN** two focus-scoped shortcuts bind F7 and the keyboard moves from the first to the second
- **THEN** F7 answers for the first, then for the second, and with the keyboard in neither it is not
  taken

#### Scenario: Two diffs on one page

- **WHEN** the keyboard is in the first of two diffs and F7 is pressed
- **THEN** the first diff steps to its next change and the second does not move

### Requirement: A key is named by what it is, on every host

A key press SHALL reach the host under the DOM's name for its key, whatever character it types, so
that a chord written once matches on every host. On macOS a function key SHALL skip the input
method, which composes nothing with it, and a press with ⌃ SHALL be named by its letter, never by the
control character it makes.

Where Option changed the character a key types, on a Mac, an iPhone or an iPad and in a browser on one, a chord
SHALL answer to the character typed and then to the key, as the keyboard's own layout names it. A key of the digit row
SHALL be named by its digit, whatever the layout types on it, and a key that types a letter of another script by what it
types under Command, or on an iPhone or an iPad, which do not tell it, by the letter a US keyboard has there. In a Mac's
window a press with Command SHALL be named by what the key types under Command, as a menu's chord is. On the web a
punctuation key SHALL be named only where the press typed what Option types on that key of a US keyboard, because the
browser reports no other layout's punctuation. Anywhere else a press SHALL have the one name it types, since AltGr on Windows arrives as Ctrl and Alt and types ordinary characters. On the web
Option alone SHALL NOT reach a chord by the key while a field takes the text, where the press is the character it types.

#### Scenario: F7 on a Mac

- **WHEN** the macOS shell receives the key code of F7, which types U+F70A
- **THEN** the host receives `F7`

#### Scenario: Option and a letter

- **WHEN** a `Shortcut` binds ⌥⌘C and C is pressed with both on a US keyboard, which types `ç`
- **THEN** it answers, on the web and on Photon

#### Scenario: A layout whose letters move

- **WHEN** ⌥⌘A is pressed on an AZERTY keyboard, whose A stands where a US keyboard has Q
- **THEN** the chord of A answers, and the chord of Q does not

#### Scenario: A character a layout reaches with Option

- **WHEN** a `Shortcut` binds ⌥⌘[ and 5 is pressed with both on a German keyboard, which types `[`
- **THEN** the chord of the bracket answers, and a chord of ⌥⌘5 does not

#### Scenario: A digit an AZERTY keyboard types with Shift

- **WHEN** a `Shortcut` binds ⌥⌘2 and the key is pressed with both on an AZERTY keyboard, which types `ë` there and `é`
  with no modifier
- **THEN** it answers, on the web and on Photon

#### Scenario: A letter of a Russian keyboard

- **WHEN** a `Shortcut` binds ⌃⌥C and the key that types `с` is pressed with both on a Russian keyboard
- **THEN** it answers, on the web, on a Mac and on an iPhone

#### Scenario: A key the browser numbers as another

- **WHEN** ⌥⌘ and Ü are pressed on a German keyboard, a key browsers give the number of `[`
- **THEN** the chord of `[` does not answer, on the web or on Photon

#### Scenario: AltGr on Windows

- **WHEN** AltGr and C are pressed on a Polish keyboard, which arrive as Ctrl, Alt and `ć`
- **THEN** a chord of Ctrl+Alt+C does not answer, and the field takes the letter

#### Scenario: Control on a Mac window

- **WHEN** ⌃G is pressed in a Photon window on a Mac, where the event's character is U+0007
- **THEN** the host receives `g`

### Requirement: A shortcut that is not enabled binds nothing

A `Shortcut` whose `Enabled` is false SHALL stay in the tree and bind nothing: on the web it SHALL
carry no marker and declare no binding, and on Photon it SHALL add no binding to the frame, so the key
goes on to whatever else would take it. A `Shortcut` SHALL be enabled unless it says otherwise.

#### Scenario: A disabled chord inside an enabled one

- **WHEN** a shortcut that is not enabled binds Escape inside one that binds Escape too, and Escape is
  pressed
- **THEN** the outer one answers, and the inner one does not

#### Scenario: A disabled chord alone

- **WHEN** the only shortcut that binds Escape is not enabled, and Escape is pressed
- **THEN** nothing takes the key, and on the web the browser keeps it

### Requirement: The inner of two nested shortcuts of one chord answers

Of two shortcuts of one chord where one wraps the other, both live, the inner one SHALL answer, on
the web and on Photon, as the shortcuts nearest the focus answer first in Flutter. Of two siblings,
the later one SHALL answer, as before.

#### Scenario: A component's own Escape inside a dialog

- **WHEN** a shortcut that binds Escape wraps another that binds Escape, and Escape is pressed
- **THEN** the inner one answers, and the outer one does not

### Requirement: The find bar's Escape is its editor's own

The code editor's Escape SHALL close the find bar of the editor the keyboard is in, the bar or the
code, and SHALL bind nothing while that editor's bar is closed.

#### Scenario: Two editors with their bars open

- **WHEN** two code editors on one page have their find bars open, the keyboard is in the first, and
  Escape is pressed
- **THEN** the first editor's bar closes and the second's stays open

#### Scenario: A dialog around an editor whose bar is closed

- **WHEN** a dialog that closes on Escape holds a code editor whose find bar is closed, the keyboard
  is in the editor, and Escape is pressed
- **THEN** the dialog's Escape answers

#### Scenario: A dialog around an editor whose bar is open

- **WHEN** a dialog that closes on Escape holds a code editor whose find bar is open, the keyboard is
  in the editor, and Escape is pressed
- **THEN** the bar closes and the dialog stays open, and the next Escape closes the dialog

### Requirement: A control's chords stay in the tree while its panel is closed

A `Select`, a `Menu`, a `TimePicker` and a `DatePicker` SHALL keep the chords their panel answers to
around their tree whether the panel is open or not, enabled only while it is, so that opening the
panel moves nothing in the tree and the keyboard focus stays on a node of the frame.

#### Scenario: Opening a Select with the keyboard on Photon

- **WHEN** a `Select`'s field holds the keyboard focus and Enter opens its panel
- **THEN** the focus stays on the field, a node of the frame, where it named a path the field had left

### Requirement: A binding of Escape waits for the surface the keyboard is in

A shortcut that binds Escape SHALL leave the key to the code or sheet surface the keyboard is in while that
surface claims Escape, on the web and on Photon, as Flutter dismisses a route only for an Escape nothing under
the focus took: the surface SHALL take the key, and the shortcut SHALL NOT answer it. With nothing of its own to
close, the surface SHALL leave Escape to the shortcut, as before. A chord other than Escape SHALL answer before
the focused surface, as before, and the platform's back SHALL fire the shortcut whatever the surface holds.

#### Scenario: A code editor with its completion list open in a dialog

- **WHEN** a dialog that closes on Escape holds a code editor, the keyboard is in the editor, its completion list
  is open, and Escape is pressed
- **THEN** the list closes, what was typed stays, the dialog stays open, and the next Escape closes the dialog

#### Scenario: A spreadsheet with a cell being edited in a dialog

- **WHEN** a dialog that closes on Escape holds a spreadsheet whose cell is being edited, and Escape is pressed
- **THEN** the edit is cancelled and writes nothing, the dialog stays open, and the next Escape closes the dialog

#### Scenario: An app's chord inside the editor

- **WHEN** a page binds ⌘K around a code editor that holds the keyboard, and ⌘K is pressed
- **THEN** the page's binding answers

#### Scenario: The platform's back over an edit

- **WHEN** a dialog that closes on Escape holds a spreadsheet whose cell is being edited, and the platform's back
  is pressed on Photon
- **THEN** the dialog's binding answers, and the edit is left as it was

#### Scenario: A surface's answer is what its Escape then does

- **WHEN** a code editor, a sheet, a formula bar or a name box is asked whether Escape is its own, at rest and in
  each state that claims it
- **THEN** its answer is what its `HandleKey` then answers for Escape

### Requirement: A shortcut may belong to one keyboard tradition

A `Shortcut` given a `KeyboardConvention` SHALL answer only where the host's keyboard is of that convention, and
elsewhere SHALL leave the key to whatever else would take it. One given none SHALL answer everywhere, as before.

#### Scenario: One command, two chords

- **WHEN** a screen binds ⌥⌘F for Apple's convention and Ctrl+H for the standard one, and Ctrl+H is pressed on
  each
- **THEN** the standard host runs it and Apple's leaves the key alone
