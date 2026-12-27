# code-diff Specification

## Purpose
Two versions of a text and what differs between them, drawn by the write-once `CodeDiff` over rows
that are not all lines of its documents, the same on the web and on Photon.

## Requirements

### Requirement: The two sides stay level

Side by side, a `CodeDiff` SHALL pad the side with fewer lines at every change, so the first line
after a change is on the same row on both sides.

#### Scenario: A line replaced by two

- **WHEN** a diff compares `a`, `b`, `c` with `a`, `X`, `Y`, `c`
- **THEN** each side draws its own `c`, and the two are at the same height, the original on the left

#### Scenario: A patch written with no context

- **WHEN** a patch whose two hunks only add lines, written with no context (`git diff -U0`), is drawn
  side by side
- **THEN** each hunk's header stands on the same row on both sides

### Requirement: Inline, the removed lines stand before what replaced them

Inline, a `CodeDiff` SHALL draw the lines a change removed between the lines that replaced them, in
one column, with the original's line numbers beside the modified's.

#### Scenario: A line replaced

- **WHEN** an inline diff compares `a`, `b`, `c` with `a`, `X`, `c`
- **THEN** `a`, `b` and `X` are drawn in that order, in one column

### Requirement: An unchanged run folds into a row that opens

A run of unchanged lines longer than `Context` on each side of a change SHALL fold into one row that
says how many lines it holds, and a press on that row SHALL open the run on both sides, leave the
caret where it was, and leave the keyboard in the side pressed.

#### Scenario: A press on a fold

- **WHEN** a diff of 100 lines with one change at line 90 is drawn, and its fold is pressed through
  the host's own dispatch
- **THEN** line 10 is not drawn before the press, is drawn on both sides after it, and the caret did
  not move

#### Scenario: F7 after a press on a fold

- **WHEN** a fold is pressed, and then F7
- **THEN** the side pressed has the keyboard and the step moves its caret, in a browser as on Photon

#### Scenario: A fold with no words of its own

- **WHEN** a code block draws a fold its caller gave no label
- **THEN** the row says how many lines it hides, and so does its pressable's accessible name

### Requirement: The steps reach every change and wrap

F7 and the toolbar's next button SHALL move both carets to the next change after the modified caret,
Shift+F7 and the previous button to the one before it, wrapping at either end, and each step SHALL
reveal the change it reaches.

#### Scenario: Two changes

- **WHEN** a diff opens with changes at lines 10 and 80, and next is pressed twice
- **THEN** the caret is on line 10 when it opens, on line 80 after the first press, and back on line
  10 after the second

#### Scenario: A change that removed the end of the text

- **WHEN** a diff of 40 lines against their first 30, with one change at line 5, is stepped twice
- **THEN** the first step puts the caret on the last line, and the second wraps to line 5

### Requirement: The modified side edits and is compared again

When a `CodeDiff` compares two texts and is not `ReadOnly`, its modified side SHALL take edits,
compare the edited document again, and call `OnChanged` with the whole text. A patch's view SHALL
read only, and its editors SHALL hold the lines the patch quotes.

#### Scenario: A character typed

- **WHEN** `x` is typed at the start of the modified side of a diff of `a`, `b` against itself
- **THEN** `OnChanged` receives `xa` and `b` on two lines, and the toolbar counts one line added and
  one removed

#### Scenario: A patch

- **WHEN** a diff opens one file of a patch with two hunks
- **THEN** its editor reads only, each side shows the second hunk's header where the patch leaves
  lines out, and its lines are numbered as the file numbers them

#### Scenario: A patch line holding a bare carriage return

- **WHEN** a patch quotes a line holding a carriage return that no line feed follows
- **THEN** the modified side's editor holds it as one line, as the patch does

### Requirement: What a code surface draws takes no Tab stop

What a code surface draws is the field's own text, hidden from a reader, who hears it as the field's value. Nothing drawn
in it SHALL be a Tab stop, on the web and on Photon: a fold's row stays a target for a pointer, and the keyboard reaches
what it hides through the field, as the caret opens a fold it moves into.

#### Scenario: A diff with folds

- **WHEN** a diff of 40 lines with one change in the middle is drawn
- **THEN** no element under the drawing's `aria-hidden` takes the keyboard on the web, the folds carry `tabindex="-1"`,
  and Photon's stops inside each side are the side alone, while its folds still take a press

### Requirement: A changed word reads in every theme

The text of a word a diff marks as changed SHALL be drawn in the theme's primary text, on both targets, and the word's
wash SHALL be weak enough that the primary text reads on it at 4.5:1 or more in every bundled theme and in Material
themes made from a seed, light and dark, at either contrast. The rest of a changed line keeps its syntax colours.

#### Scenario: A changed digit

- **WHEN** a diff of `var total = 7;` against `var total = 9;` is drawn
- **THEN** the 7 and the 9 are drawn in the theme's primary text, and each `var` in the theme's keyword colour

#### Scenario: Every theme

- **WHEN** the primary text is measured on a changed word's wash, for an added and a removed word, light and dark, at
  either contrast, in Photon's theme, Material's and Material's from a red, a green and a violet seed
- **THEN** it reads at 4.5:1 or more in every case

### Requirement: A long diff opens on the rows a view can show

A `CodeDiff` that scrolls its code SHALL build, on its first frame and in the page a server writes, the rows a view as tall as
its fixed `Height`, its `MaxHeight` or 4,320 dp could show, on each side, however many the comparison has.

#### Scenario: A long file with its unchanged lines in view

- **WHEN** a diff of two files of 10,000 lines, no run of them folded, fills an 800 by 600 window
- **THEN** its first frame builds as many rows as that of files of 1,000 lines

#### Scenario: A diff kept under a tab

- **WHEN** a person scrolls a diff the app keeps, the app shows another tab in its place, and then the diff again
- **THEN** its new view stands at the top, and its first frame holds the rows there

### Requirement: A row that stays in view keeps what is drawn for it

On the web, a scroll of a `CodeDiff` that scrolls its code SHALL leave the elements of every row that stays among the rows it builds
as they are, on both sides, in the code and in the gutters.

#### Scenario: A notch of the wheel

- **WHEN** a diff of two files of 2,000 lines, no run of them folded, is scrolled by three rows
- **THEN** the rows still in view and their numbers are the elements they were, on both sides
