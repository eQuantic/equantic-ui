## ADDED Requirements

### Requirement: An editor's controller holds its focus node

`CodeEditorController.FocusNode` SHALL be the node of the surface that draws it: `RequestFocus()` on it SHALL put the
keyboard in the code, on the next frame that draws the editor when none has yet, and it SHALL answer and tell whether the
editor has it. An editor that loses the keyboard SHALL close its completion list, its hover card and its signature hint,
and end its typing run. `CodeEditor` with `autofocus` SHALL take the keyboard when it appears, as a field does.

#### Scenario: A file opens

- **WHEN** a press opens a file and calls `RequestFocus()` on the node of a controller no frame has drawn, and `x` is
  typed
- **THEN** `x` is in the editor's document, on the web and on Photon

#### Scenario: The keyboard leaves

- **WHEN** an editor shows its completion list and a field beside it is pressed
- **THEN** the list is closed, and the controller's node answers `HasFocus` false

### Requirement: The find field and the go-to field take the keyboard from the code

The find field and the go-to field SHALL take the keyboard when their chord is pressed in the code, and closing them SHALL
give it back to the code. The find chord SHALL give the keyboard to a find bar that is open already.

#### Scenario: Find

- **WHEN** ⌘F is pressed in an editor and `two` typed, on the web and on Photon
- **THEN** the find field holds `two`, and Escape gives the keyboard back to the code

#### Scenario: Find again from the code

- **WHEN** the find bar is open, the code is pressed, and ⌘F is pressed
- **THEN** the find field has the keyboard

### Requirement: A surface the walk reached takes what is typed on Photon

On Photon, Tab SHALL land on a code surface or a sheet with its focus ring and the next Tab SHALL go on. Any key the
surface's model claims, but Tab and Escape, and any text SHALL enter it and be taken by it: a space, a character its
layout writes with Option or AltGr, and what the platform's input method composes included. The text of a chord is none.
Enter SHALL enter it and write nothing.

#### Scenario: Tab through an editor

- **WHEN** an editor stands between two buttons and Tab is pressed twice from the first
- **THEN** the second button has the focus and the document is as it was

#### Scenario: Typing where Tab landed

- **WHEN** Tab lands on an editor and `x` is typed
- **THEN** `x` is in the document, and the next Tab is the editor's

#### Scenario: A space, an at sign and an accent where Tab landed

- **WHEN** Tab lands on an editor and the first thing typed is a space, `@` written with Option on a Mac or with AltGr on
  Windows, or `á` composed from a dead key
- **THEN** it is in the document, and what is typed next goes after it
