## ADDED Requirements

### Requirement: Each reference is coloured in the entry and outlined on the grid

While an input the calculator claims is edited, each reference of its text SHALL be drawn, in the cell's editor and
in the formula bar, in a tone of the theme's sheet slot (`SheetTheme.References`), and the range it names SHALL be
outlined on the grid in the same tone, on the web and on Photon. The same range SHALL take the same tone whatever its
anchors, distinct ranges SHALL take the slot's tones in order of first appearance, cycling past the slot's last, and
the marks SHALL follow the text as it is typed, before it is a whole formula. Each range SHALL be outlined solid,
except the range being pointed in Point mode, which SHALL be outlined dashed. A theme that names the slot's tones
SHALL have them taken as they are. A theme that does not SHALL have them derived from its data series
(`IAppTheme.Data.Series`) by one function of the vocabulary: each hue keeps its OKLCH hue and only its lightness moves
until the tone reaches at least 4.5:1 against the surface the entry is drawn on (the slot's cell background, else the
theme's surface), in every leg of the token (light, dark and their higher-contrast pair), a hue that already passes
being kept; and the browser SHALL draw the tones the server derived, computing none.

#### Scenario: Three references

- **WHEN** D5 is active and `=A1+B2:C3+$A$1` is typed
- **THEN** both `A1` and `$A$1` are drawn in the first reference tone and `B2:C3` in the second, A1 is outlined in
  the first and B2:C3 in the second, in the cell's editor, in the formula bar and on the grid, on the web and on Photon

#### Scenario: An unfinished formula

- **WHEN** D5 is active and `=SUM(A1,` is typed
- **THEN** `A1` is drawn and A1 is outlined in the first reference tone

#### Scenario: Past the palette

- **WHEN** a formula names nine distinct cells and the slot holds eight tones
- **THEN** the ninth reference takes the first tone

#### Scenario: A theme's tones

- **WHEN** the app's theme names `SheetTheme.References` as two colours and `=A1+B1` is being typed
- **THEN** A1's text and outline are drawn in the first of them and B1's in the second, unchanged

#### Scenario: The default tones pass

- **WHEN** the tones of the default theme and of every theme the SDK ships are derived
- **THEN** every leg of every tone is at least 4.5:1 against the same leg of its surface, and keeps its hue's OKLCH
  hue; with `PhotonTheme`, the yellow hue `#eda100` becomes `#a16c00` (4.51:1 on `#FFFFFF`) in light mode and stays
  `#c98500` (5.80:1 on `#14181E`) in dark mode

#### Scenario: The browser draws the server's tones

- **WHEN** a page's theme names no sheet slot
- **THEN** the theme the page materializes carries the derived tones, equal to the C# ones, and the twin computes none

#### Scenario: Nothing marked without a formula

- **WHEN** D5 is active and `A1+B1` is typed, with no leading `=`
- **THEN** the text is drawn in the cell's ink and nothing is outlined

### Requirement: Point mode writes a reference from the grid

While an input the calculator claims is edited in Enter mode with the caret where an operand may start (after `=`, an
operator, `(`, the culture's argument separator or the range operator `:`) and no completion list shows, an arrow SHALL write, at the caret,
the reference of the cell one step from the edited cell, and Shift with that first arrow the range from the edited
cell to that cell, and the entry SHALL be in Point mode. Each new point SHALL start from the edited cell. In Point mode an arrow
SHALL move the pointed cell and rewrite its reference, Shift with an arrow SHALL stretch it to a range from its
anchor, and Ctrl (⌘ on a Mac) with an arrow SHALL move it to the data's edge. While a claimed input is edited in any
mode with the caret where an operand may start, a press on a cell outside the editor SHALL write that cell's
reference instead of committing, a drag SHALL write the range it covers, and a press on a column or row header SHALL
write the whole column or row; where the caret is not at such a place, a press SHALL commit as it does for any
entry. Text typed or composed SHALL leave the
reference written and Point mode, in Enter mode; F2 in Point mode SHALL switch to Edit mode. The same rules SHALL hold
whether the cell's editor or the formula bar holds the caret, on the web and on Photon.

#### Scenario: Arrows and Shift

- **WHEN** B1 is active, `=` is typed, ↓ is pressed, then Shift+↓
- **THEN** the entry reads `=B2` in Point mode, then `=B2:B3`, and B2:B3 is outlined

#### Scenario: Shift on the first arrow

- **WHEN** D2 is active, `=` is typed and Shift+↓ is pressed
- **THEN** the entry reads `=D2:D3` in Point mode, and D2:D3 is outlined dashed

#### Scenario: A second point starts from the edited cell

- **WHEN** B2 is active, `=` is typed, ↓ and Shift+↓ are pressed, `+` is typed and ↓ is pressed
- **THEN** the entry reads `=B3:B4+B3` in Point mode, `+` having left Point mode for Enter mode first

#### Scenario: An arrow after a separator

- **WHEN** D2 is active, `=SUM(1,2,3,` is typed and ← is pressed
- **THEN** the entry reads `=SUM(1,2,3,C2` in Point mode

#### Scenario: An arrow after a colon

- **WHEN** B5 is active, `=SUM(A1:` is typed and ↓ is pressed
- **THEN** the entry reads `=SUM(A1:B6` in Point mode

#### Scenario: A press after an operator

- **WHEN** the entry reads `=B2:B3+` and D4 is pressed
- **THEN** the entry reads `=B2:B3+D4`, B1 is still being edited, and Enter commits it into B1

#### Scenario: A drag writes a range

- **WHEN** the entry reads `=SUM(` and the pointer is pressed on C2, dragged to C5 and released
- **THEN** the entry reads `=SUM(C2:C5`

#### Scenario: A press in Edit mode

- **WHEN** the entry reads `=D3+` in Edit mode with the caret at its end and F5 is pressed
- **THEN** the entry reads `=D3+F5`

#### Scenario: A press on a column header

- **WHEN** the entry reads `=` and the header of column F is pressed
- **THEN** the entry reads `=F:F`

#### Scenario: No slot, no point

- **WHEN** B1 is active, `=5` is typed and ↓ is pressed
- **THEN** B1 holds `=5` and B2 is the active cell

#### Scenario: A press with no slot commits

- **WHEN** B1 is active, `=5` is typed and F5 is pressed
- **THEN** B1 holds `=5` and F5 is the active cell

#### Scenario: F2 leaves Point mode

- **WHEN** the entry reads `=D3` in Point mode and F2 is pressed, then ←
- **THEN** the entry is in Edit mode, nothing was written, and its caret stands between `D` and `3`

#### Scenario: A composition inside a formula

- **WHEN** the entry reads `=B2` in Point mode, `&"` is typed, an input method composes `あ` and commits it, and `"` is
  typed
- **THEN** the entry reads `=B2&"あ"` in Enter mode, `B2` still in the first reference tone and the text in the cell's
  ink, through the web's text door and Photon's host

### Requirement: F4 cycles a reference's anchors

F4, and ⌘T on a Mac, SHALL change a cell reference, while a claimed input is edited, from relative to absolute, to
an anchored row, to an anchored column, and back to relative. With nothing selected it SHALL change the one cell
reference the caret is in or stands right after, so only the end of a typed range at the caret changes; with text
selected, every cell reference the selection touches SHALL take the state that follows the first one's; in Point mode
the pointed reference SHALL change whole, both ends of a range together. The references changed SHALL be left
selected. The change SHALL be one step of the entry's own undo, and the keys SHALL claim nothing while no claimed
input is edited.

#### Scenario: The cycle

- **WHEN** the entry reads `=A1` with the caret after it and F4 is pressed four times
- **THEN** it reads `=$A$1`, `=A$1`, `=$A1` and `=A1` in turn, the reference selected each time

#### Scenario: A typed range cycles the end at the caret

- **WHEN** the entry reads `=A1:B2` with the caret after it, in Enter mode and again in Edit mode, and F4 is pressed
  four times
- **THEN** it reads `=A1:$B$2`, `=A1:B$2`, `=A1:$B2` and `=A1:B2` in turn

#### Scenario: A pointed range cycles whole

- **WHEN** C20 is active, `=` is typed, ↓ and Shift+↓ and Shift+→ are pressed, and F4 is pressed
- **THEN** the entry reads `=$C$21:$D$22`, still in Point mode

#### Scenario: Typing replaces what F4 changed

- **WHEN** the entry reads `=A1+B1` in Edit mode with the caret between `A` and `1`, F4 is pressed and `X` is typed
- **THEN** the entry reads `=X+B1`

#### Scenario: The caret inside a reference

- **WHEN** the entry reads `=A1+B2` with the caret between `B` and `2` and F4 is pressed
- **THEN** it reads `=A1+$B$2`

#### Scenario: A selection

- **WHEN** the whole of `=A1+B2` is selected and F4 is pressed
- **THEN** it reads `=$A$1+$B$2`, and one undo of the entry gives `=A1+B2` back

#### Scenario: A selection of mixed states follows the first

- **WHEN** `A1:$B$2` of `=A1:$B$2` is selected and F4 is pressed
- **THEN** it reads `=$A$1:$B$2`

#### Scenario: F4 at rest is not the sheet's

- **WHEN** nothing is being edited and F4 is pressed
- **THEN** the sheet does not claim the key

#### Scenario: A Mac's chord

- **WHEN** the keyboard follows Apple's convention, the entry reads `=A1` and ⌘T is pressed
- **THEN** it reads `=$A$1`

### Requirement: Function names complete and their arguments are hinted

While a claimed input is edited, a name typed where an operand may start SHALL open a list of the catalogue's names
that start with it, case aside, as the entry shows them in the culture (as the calculator's `Display` writes them),
the app's own included, in alphabetical order with the first selected; a name typed that starts no name SHALL open no
list. ↑ and ↓ SHALL move in the list, Tab SHALL
write the selected name and `(`, Escape SHALL close the list and leave the entry open, and a press on a name SHALL
write it as Tab does without committing the entry; a name written with its `(`, by Tab or by a press, SHALL open its hint at
once, as a typed `(` does. Inside a call, a hint SHALL stand below the entry, its left under the name of the call it
explains, and show the function's
parameters separated by the culture's argument separator, an optional parameter in brackets, with the parameter of the
argument the caret is in marked, following the caret as it moves. A repeating parameter SHALL expand, numbered by the
argument: while the caret's argument is a declared parameter the hint SHALL show the declared ones and a trailing
`...`; past them it SHALL show a leading `...`, the current parameter, the next one and a trailing `...`. The list SHALL be
named by the door the keyboard is in with its selected name pointed at, on the web as on Photon, and when the formula
bar holds the caret the list and the hint SHALL stand under the bar, outside its field, each under the text it follows
where the bar shows it, a long entry slid across the field included.

#### Scenario: Completion

- **WHEN** `=co` is typed in `en-US` over the standard catalogue
- **THEN** the list offers `CONCAT`, `CONCATENATE`, `COUNT`, `COUNTA` and `COUNTBLANK` in that order, `CONCAT`
  selected, and Tab makes the entry `=CONCAT(`

#### Scenario: Completion by prefix only

- **WHEN** `=um` is typed in `en-US`
- **THEN** no list opens

#### Scenario: Arrows in the list

- **WHEN** the list for `=co` shows and ↓ is pressed
- **THEN** `CONCATENATE` is selected, the entry still reads `=co`, and no reference was written

#### Scenario: Tab opens the hint of the name it writes

- **WHEN** the list for `=co` shows, ↓ is pressed and then Tab
- **THEN** the entry reads `=CONCATENATE(` and the hint of `CONCATENATE` shows at once, its first parameter marked, and
  typing `B2,` marks the second

#### Scenario: Escape closes only the list

- **WHEN** the list for `=co` shows and Escape is pressed
- **THEN** the list is gone and the entry still reads `=co`

#### Scenario: An app's own function

- **WHEN** the app's catalogue adds `DOUBLE` and `=dou` is typed
- **THEN** the list offers `DOUBLE`

#### Scenario: The hint stands under its call

- **WHEN** `=A1+A2+A3+A4+A5+SUM(1,` is typed in the formula bar
- **THEN** the hint's left stands under `SUM`, not at the field's start

#### Scenario: The bar's list follows a long entry

- **WHEN** a formula longer than the formula bar is typed in it, ending in `+co`
- **THEN** the bar slides the entry to keep the caret in view, and the list stands under `co` where the bar shows it

#### Scenario: The argument hint

- **WHEN** D5 is active and `=SUM(1,` is typed in `en-US`
- **THEN** the hint stands below D5 and reads `SUM(number1, [number2], ...)` with `[number2]` marked

#### Scenario: A repeating parameter expands

- **WHEN** `=SUM(1,2,3,` is typed in `en-US`
- **THEN** the hint reads `SUM(..., [number4], [number5], ...)` with `[number4]` marked

#### Scenario: The hint in the culture

- **WHEN** `=SUM(1;` is typed in `pt-PT`
- **THEN** the hint reads `SUM(number1; [number2]; ...)` with `[number2]` marked

#### Scenario: The hint follows the caret

- **WHEN** the entry reads `=SUM(1,2)` and the caret moves from after `2` to after `1`
- **THEN** the marked parameter moves from `[number2]` to `number1`

#### Scenario: The list is heard

- **WHEN** the list for `=co` shows on the web
- **THEN** the sheet's door says it completes from a list, names the list, and points at the option for `CONCAT`

#### Scenario: The formula bar's list opens over the grid

- **WHEN** the formula bar holds the caret and `=co` is typed into it
- **THEN** the list stands under the bar, outside its field and over the grid, whole, its rows aligned under `co`;
  the bar's door says it completes from a list, names the list and points at `CONCAT`, on the web, keeping the textbox
  role a textarea has, and Photon announces `CONCAT` selected

#### Scenario: A press on the formula bar's list

- **WHEN** the formula bar's list for `=co` lies over cell B3 and its row for `COUNTA` is pressed
- **THEN** the entry reads `=COUNTA(`, it is still being edited with the bar holding the keyboard, and the grid's
  selection has not moved, on the web and on Photon

#### Scenario: The formula bar's hint

- **WHEN** the formula bar holds the caret and `=SUM(1,` is typed into it
- **THEN** the hint stands under the bar, outside its field, reading `SUM(number1, [number2], ...)` with `[number2]`
  marked
