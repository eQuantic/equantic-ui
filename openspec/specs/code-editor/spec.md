# code-editor Specification

## Purpose
The write-once `CodeEditor` as a person presses it: where a press on its code puts the caret, and
which presses are not its code's, the same on the web and on Photon.

## Requirements

### Requirement: A press under a bounded editor's code is the end of the document

A bounded `CodeEditor` (one that fills its place or has a fixed height) SHALL draw its code as tall as
its viewport however short the file, from its first frame. A press under every row its code draws SHALL put
the caret at the end of the document and give the editor the keyboard, and a drag from there SHALL select
back to where it stops. A row after the last line, a diff's filler, SHALL take a press as any filler does: on
the line, at the press's column.

#### Scenario: Under a two-line file

- **WHEN** an editor 400 tall holding `one` and `two three` is pressed 300 below its top, under the
  second column of its last line
- **THEN** the caret is at the end of `two three`, and the editor has the keyboard

#### Scenario: On its first frame

- **WHEN** that editor is pressed 300 below the top of its code after the one frame that first drew it
- **THEN** the caret is at the end of `two three`, and the editor has the keyboard

#### Scenario: A diff's fillers after the last line

- **WHEN** a side of three lines ends with two filler rows, and the second filler is pressed at the
  third column
- **THEN** the caret is on the last line at its third column, and a press below the fillers is at the
  end of the document

#### Scenario: A drag from under the code

- **WHEN** that press is dragged to the second column of the first line and released
- **THEN** the selection runs from the end of the document back to the second column of the first line

### Requirement: A press outside an editor is not its code's

A press SHALL land on an editor's code only where the code is on screen: the part of the code that runs
past the viewport showing it, and the part of a completion list that left the view with its line,
SHALL take no press.

#### Scenario: Under a scrolled editor

- **WHEN** an editor 200 tall holding 60 lines stands above a box, and the box is pressed 100 below the
  editor
- **THEN** the caret stays where it was, and the editor does not take the keyboard

### Requirement: Undo and redo raise the edit they made

`CodeEditorController.Changed` SHALL carry the edits an undo or a redo made, in one `CodeChange`: the range
each replaced, the text it removed and the text it wrote. A change with no edits, `Replaced`, SHALL mean
only a document replaced whole.

#### Scenario: Undoing a word

- **WHEN** `ab` is typed into an empty editor and undone
- **THEN** `Changed` carries one change whose one edit removed `ab` from 0:0 to 0:2 and wrote nothing

### Requirement: A code surface draws its notes over its code and caret

A `CodeSurface`'s `Notes` SHALL be positioned nodes, each drawn at its start and top in the surface's
coordinates, over its child and over its carets, on both targets, and the server SHALL write them where
the client does. While the pointer is over a note the realizer SHALL report nothing to the surface's
model, and a press on a note SHALL NOT move the caret. A note SHALL be clipped as the surface's options
are, and on a surface drawn under a transform it SHALL take the pointer in its own shape, not in the box
around it.

#### Scenario: A note over the caret

- **WHEN** a surface carries a note whose box covers the caret
- **THEN** the note is drawn over the caret, and a press on it leaves the selection where it was

#### Scenario: A turned surface

- **WHEN** a surface turned 30 degrees carries a note, and the pointer is in a corner of the box around
  the turned note that the note does not reach
- **THEN** the pointer is the code's there, and a press there moves the caret

### Requirement: The hosts report a pointer passing over a code surface and leaving it

Both realizers SHALL hand a code surface's model `PointerPhase.Hover`, with the pointer's position in
the surface's coordinates, when a pointer moves over the surface with nothing pressed, and
`PointerPhase.Exit` when it leaves the surface. A pointer moving with a press held SHALL hand the model
no `Hover`, wherever the press began, and a finger none at all. What is drawn over the code takes the
pointer before the surface does: a control, a field, the surface's options and its notes.

#### Scenario: A pointer passing over the code

- **WHEN** a mouse moves over a code surface with no button down and then leaves it
- **THEN** the model hears `Hover` at each position and then `Exit`

#### Scenario: A drag over the code

- **WHEN** a press held on a button above the editor moves over the code, and is released there
- **THEN** the model hears no `Hover` until the pointer moves with nothing pressed

### Requirement: A measured grid places text by its advance

The code engine SHALL place a caret, a selection band, a press and the column a vertical move aims at
by the measured advance of the line's text when its grid carries a measurer, and by its monospaced pitch
when it does not. Measured, a caret before a column SHALL stand where the text before it ends, a band
SHALL run from where its first character begins to where its last one ends, a press SHALL land on the
nearer side of the text element under it and never inside one, and ↑ and ↓ SHALL aim at the same
distance from the line's start rather than the same count of characters. A grid with no measurer SHALL
place everything exactly as before.

#### Scenario: A caret in a proportional face

- **WHEN** an editor whose grid measures `iii` as 9 points and `iiiW` as 21 holds the line `iiiWi`
  and its caret is placed after `W`
- **THEN** the caret stands 21 points from the line's start

#### Scenario: A press between two characters of different widths

- **WHEN** the same line is pressed 16 points from its start, nearer the end of `W` than its beginning
- **THEN** the caret stands after `W`

#### Scenario: A vertical move by distance

- **WHEN** a measured editor holds `WWWW` over `iiiiiiiiii`, where four `i` are as wide as one `W`,
  and ↓ is pressed with the caret after the first `W`
- **THEN** the caret stands after the fourth `i` of the second line

#### Scenario: The monospaced editor is unchanged

- **WHEN** a code editor whose grid carries no measurer holds a line with a tab, a wide character and
  an emoji
- **THEN** its carets, bands and presses land on the cells they landed on before this change

### Requirement: The hosts report the modifiers a pointer passes with

Every host SHALL hand a code surface the modifiers held with each pointer event, read as its keys are read
(⌘ is Command and ⌃ is Control on a Mac, Ctrl is Command elsewhere), and SHALL hand it a hover at the pointer's
last place whenever the held modifiers change while the pointer rests over it, wherever the keyboard is. That
place SHALL be the point on the screen the pointer stands on, read against the code as it stands then: a
press SHALL end the rest, so no hover is handed during it, and its release SHALL rest the pointer where it was
released. A press SHALL carry ⇧, ⌥, ⌃ and ⌘ alike.

#### Scenario: ⌘ pressed with the pointer at rest

- **WHEN** the pointer rests over a code surface in a Photon window on macOS and ⌘ is pressed
- **THEN** the surface hears a hover at the same place, with Command

#### Scenario: The code scrolled under a pointer at rest

- **WHEN** the pointer rests on `total`, the code scrolls a line under it, and ⌘ is pressed
- **THEN** the surface hears a hover over the name now under the pointer, on the next line

#### Scenario: ⌘ after a drag

- **WHEN** the pointer presses `total`, drags to `amount` and is released there, and ⌘ is pressed with no move
- **THEN** the surface hears a hover over `amount`, and `total` is not underlined

#### Scenario: ⌘ during a press

- **WHEN** the pointer presses the code and ⌘ is pressed before it is released
- **THEN** the surface hears no hover, and no link shows

#### Scenario: ⌥ and a press in a macOS window

- **WHEN** ⌥ is held and the code is pressed in a Photon window on macOS
- **THEN** a caret is added where it was pressed, as on the web

### Requirement: A code surface says what the pointer looks like over it

`ICodeSurfaceModel.CursorAt` SHALL answer the pointer's look at a position in the surface's coordinates, and
both realizers SHALL show it as the pointer moves over the surface: the text cursor over the code, and the hand
over a link.

#### Scenario: The hand over a link

- **WHEN** ⌘ is held over a word whose definition a provider answers
- **THEN** `CursorAt` answers the hand there, the web surface's cursor is `pointer`, and Photon shows the
  pointing hand

### Requirement: A bounded editor's code never makes its viewport scroll by itself

A bounded `CodeEditor` SHALL scroll vertically only by as much as its code is taller than the room its
viewport shows it in: never by a scrollbar's thickness, never by a height its viewport had before, on the web
and on Photon, with or without its line numbers. A file longer than its viewport SHALL scroll to its last line.

#### Scenario: A short file with a long line, where scrollbars take space

- **WHEN** an editor filling a box 600 tall holds three lines, one of them wider than the editor, in a browser
  whose scrollbars take 17px
- **THEN** the editor does not scroll vertically, and a press under its last line puts the caret on that line
  and gives its input the focus

#### Scenario: A pane that shrinks

- **WHEN** an editor 400 tall holding two lines is made 300 tall
- **THEN** on the next frame its code is 300 tall and it has nothing to scroll

#### Scenario: No line numbers, a long file

- **WHEN** an editor 300 tall with no line numbers holds 60 lines
- **THEN** it scrolls to its last line

### Requirement: A finger's press reaches a code surface once

A code surface SHALL hand its model one press for a touch or a pen, read from the `pointerdown`, across the render that
press causes. The compatibility `mousedown` the browser sends after the touch ends SHALL press nothing. A mouse's press
SHALL be read from its `mousedown`, which carries the click count, after a finger's as before it.

#### Scenario: A finger's press and the render it causes

- **WHEN** a finger presses the code, the surface renders again, and the browser then sends its compatibility `mousedown`
- **THEN** the model has heard one press

#### Scenario: A mouse after a finger

- **WHEN** a finger has pressed the code, and a mouse then presses it
- **THEN** the mouse's press is read from its `mousedown`, with its click count

### Requirement: A release over what is drawn on the code is not the code's

A release over a note, the completion list or a pressable drawn inside a code surface SHALL reach neither the model nor
the pointer at rest, as the press there does not. The surface SHALL still release a capture it took, and a drag that began
on the code SHALL end where it is released, whatever is drawn there.

#### Scenario: A release over the list

- **WHEN** a press and its release land on the completion list
- **THEN** the model hears no release, and the pointer rests on nothing of the code

#### Scenario: A drag from the code to the list

- **WHEN** a drag begins on the code and is released over the list
- **THEN** the model hears its press and its release

### Requirement: A line wider than the view is drawn whole and scrolls sideways

A `CodeEditor`, a `CodeBlock` and each side of a `CodeDiff` SHALL draw every run of a line wider than their view whole,
never cut with an ellipsis, and SHALL scroll sideways as far as the line's last character, on the web and on Photon. A
folded header's marker SHALL count as part of its line.

#### Scenario: A line of several runs

- **WHEN** an editor 700 wide holds a line of a hundred characters whose tokens are drawn in several colours
- **THEN** each of its runs is drawn whole, and the code scrolls until the line's last character is in the view

#### Scenario: A line of one run

- **WHEN** the line is one comment, drawn as one run
- **THEN** it is drawn whole, and the code scrolls until its last character is in the view

#### Scenario: A folded header that is the widest line

- **WHEN** the widest line is a folded region's header, with its marker after its text
- **THEN** the text and the marker are drawn whole, and the code scrolls to the marker's end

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

### Requirement: A long file opens on the lines a view can show

A `CodeEditor` that scrolls its code SHALL build, on every frame, a number of lines that does not grow with the file. Before
its view is measured, on its first frame and in the page a server writes, it SHALL take the view for as tall as it can turn
out to be: its fixed `Height` or its `MaxHeight`, and never over 4,320 dp. The first frame SHALL leave no line of the view
blank in a window up to that height. An editor as tall as its code SHALL build all of it.

#### Scenario: Twenty thousand lines

- **WHEN** an editor that fills an 800 by 600 window opens a file of 20,000 lines
- **THEN** its first frame builds as many lines as that of a file of 1,000, and the lines at the top of the file are drawn

#### Scenario: A tall window

- **WHEN** the window is 4,000 dp tall
- **THEN** the first frame has a line everywhere the measured one has

#### Scenario: A view mounted again

- **WHEN** an editor that was asked to show line 5,000 grows with its code and then scrolls it again
- **THEN** the first frame of its new view, which stands at that line, holds the lines there

#### Scenario: A file kept under a tab

- **WHEN** a person scrolls an editor the app keeps, the app shows another tab in its place, and then the editor again
- **THEN** its new view stands at the top, or where the editor was last asked to go, and its first frame holds the lines there

#### Scenario: A pane closed to no height

- **WHEN** the pane an editor fills is closed to a height of zero after its person scrolled away from the line it was asked to
  show
- **THEN** no frame is asked for while the pane stays closed, and the editor stands where the person left it when it opens

#### Scenario: The page a server writes

- **WHEN** a server renders a page with that editor
- **THEN** its HTML holds the first lines of the file and not the 20,000

### Requirement: A line that stays in view keeps what is drawn for it

On the web, a scroll of a `CodeEditor` that scrolls its code SHALL make the elements of the lines that come into the lines it builds,
and SHALL leave the elements of every line that stays in them as they are, in the code and in the gutter, whether or not a mark, a
caret or a selection is among them.

#### Scenario: A notch of the wheel

- **WHEN** an editor of 2,000 lines, scrolled to line 500, is scrolled by three lines more
- **THEN** the lines still in view and their numbers are the elements they were, and the lines that came into view are the only
  ones written

#### Scenario: The caret's line leaves the view

- **WHEN** a person scrolls until the line of the caret is not among the lines built, and then back
- **THEN** the lines in view through both are the elements they were

### Requirement: A row of code is drawn when what it says changes

A block of code SHALL draw a line's row again only when its text, its colours, what is drawn over them, its fold or the
settings of the block changed since it was drawn, and the number beside it only when the number, its mark, the caret's line,
its fold, the handlers it answers with or those settings did. A line coloured again SHALL be drawn in its new colours,
whichever line was edited.

#### Scenario: A key

- **WHEN** a character is typed in one line of an editor, on every target
- **THEN** that line's row is drawn, and no other row and no number

#### Scenario: The caret moves to another line

- **WHEN** the caret goes from one line to another
- **THEN** the numbers of the two lines are drawn, and no row

#### Scenario: A comment opens over the lines below

- **WHEN** `/*` is typed above lines of code
- **THEN** the lines below are drawn in the comment's colour

#### Scenario: An app hands the gutter another handler

- **WHEN** an app builds its editor with another `OnGutterPressed`
- **THEN** a press on a number runs the new one
