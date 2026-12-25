## MODIFIED Requirements

### Requirement: A field's node says where its selection stands

`SemanticNode.Selection` SHALL hold where the selection stands in the node's `Value`, in UTF-16 code units, its two ends equal for a caret. A code surface's node SHALL carry its model's `Reading` anchor and focus, and, when that reading is only a part of the model's text or a line of the text is drawn on no row, `SemanticNode.Whole`, the model's `ReadWhole`: the whole text, the selection counted in it, and the spans of it no row draws, as the lines under a folded header. The node of the text field being edited SHALL carry the host's anchor and caret. Every other node, a text field nobody is editing included, SHALL carry none. A password field's value SHALL be one dot for each UTF-16 code unit of its text, the dots it draws, and never the text.

#### Scenario: A field the keyboard landed in

- **WHEN** a host lands on a text field holding "Ada", presses Home, and extends the selection twice with Shift and the right arrow
- **THEN** the field's node says a selection from 0 to 2, and another field on the page says none

#### Scenario: A code surface

- **WHEN** a code surface is drawn
- **THEN** its node's selection is its model's `Reading` anchor and focus

#### Scenario: A code surface longer than the lines around its caret

- **WHEN** a code surface holds 40 lines and its caret stands on line 26
- **THEN** its node's value is the lines 16 to 36, and its `Whole` is the 40 lines with the caret at the start of line 26

#### Scenario: A code surface no longer than them

- **WHEN** a code surface holds one line
- **THEN** its node carries no `Whole`, since its value is all there is

#### Scenario: A code surface with a fold

- **WHEN** a code surface of nine lines has the five under its second line folded
- **THEN** its node's `Whole` is the nine lines, with the span the five take, and folding changed nothing else in it

#### Scenario: A password field

- **WHEN** a password field holds a six-letter secret, and the keyboard lands in it and moves one character back
- **THEN** its node's value is six dots, and its selection a caret at 5

### Requirement: Narrator reads a field's caret through UI Automation's text pattern

On Windows, a text field, an editable combobox and a code field SHALL offer UI Automation's `Text` pattern.

- Its document range SHALL be the field's whole text: the node's `Whole` when it carries one, and its value otherwise. Its selection SHALL be one range where the selection stands in that text, or none when the node has none. Its value SHALL be that text too.
- Its visible range SHALL be the lines the node's value holds.
- A range SHALL expand and move by character, as a grapheme, by word, line and paragraph, at the text's line breaks, and by document.
- Selecting a range SHALL move the field's selection through the host.
- The bridge SHALL raise `TextSelectionChanged` when a field's selection changes and `TextChanged` when its text does.

#### Scenario: A client reads the caret and moves it

- **WHEN** a UI Automation client puts the keyboard on a field holding "Ada", reads its selection, moves that range one character back, grows it to the character, and selects it
- **THEN** the selection was a range of nothing at the end of the text, the grown range reads "a", and the next frame's selection reads "a"

#### Scenario: The caret moves

- **WHEN** the caret of a field a client holds moves one character and the frame draws
- **THEN** the bridge raises `TextSelectionChanged` on the field's element, and no property-changed event

#### Scenario: A client holds a span while the caret moves down long code

- **WHEN** a UI Automation client finds "line 3" and "line 30" in a code field of 40 numbered lines, and the caret moves down to line 26
- **THEN** the two ranges still read "line 3" and "line 30", each move raised `TextSelectionChanged` and neither `TextChanged` nor a property-changed event, and the visible range reads the lines 16 to 36

### Requirement: TalkBack hears a field's caret and its edits

The Android bridge SHALL set a field's text selection from the node's selection, and SHALL mark a field a person types into, and that is not disabled, as editable. After a frame that changed the semantics tree, it SHALL report, for each such field with a selection found again by its id:

- a text-changed event when the field's whole text changed, with the text before, where the change starts, and how many code units went and came, never splitting a surrogate pair;
- a selection-changed event when the field's selection moved in that text, with its two ends and the text's length.

A field's whole text SHALL be the node's `Whole` when it carries one, and its value otherwise. The node and the events SHALL hold it all when it is no longer than 32,000 code units, a length at which the events of two keystrokes fit together in what Android carries at once whatever the script. A longer text SHALL be handed as a page of at most that many, which starts at a line where one starts near by, holds the caret away from its ends, and is the same page while the caret moves inside it. When the caret moves to another page, the bridge SHALL first report where the caret stood, counted in the new page, over a text that holds nothing at that place, and then the move.

A move over lines no row draws, as a caret's over a fold, SHALL be heard as what is drawn between its two places. The bridge SHALL first report the caret as far from where it stands now as that text is long, over a text that holds nothing at that place, and then the move, over a text that holds the drawn text between the two.

An edit of a field that does not hold the keyboard SHALL be reported only when the field's caret moved with it and stands where it ends, as a formula bar's does while a cell is typed into. After any other edit of such a field that moved its caret, the bridge SHALL report where the caret stands now over a text that holds nothing at that place, and neither the edit nor the move, so a reader that speaks what lies between two reports counts the next one from there. A field with no selection, as a sheet's surface is, SHALL have neither event.

A field a person types into SHALL say its value as its text, with its name as the hint, and SHALL carry no content description, whether or not it has a caret. Any other node that has a value SHALL say its name as the content description and its value as its state, and on an Android older than 11, which has no state, the content description SHALL say both.

#### Scenario: Typing into a field and moving its caret

- **WHEN** a person lands in a field holding "Ada", types "m", and presses the left arrow twice, while an accessibility service listens
- **THEN** the service receives a selection change to 3–3, then a text change from "Ada" starting at 3 with one code unit added and none removed, then a selection change to 4–4, then 3–3, then 2–2

#### Scenario: A code field's window slides

- **WHEN** the caret of a code field of 40 numbered lines moves down from line 1 to line 26, a line at a time, and the lines its value holds are others after each move
- **THEN** each move is one selection-changed event, counted in the 40 lines, and what lies between two of them is the line the caret left, and no text-changed event is reported

#### Scenario: An edit away from the caret

- **WHEN** a replacement changes a code field's text far from where its caret stands
- **THEN** a text-changed event says where, and how much went and came

#### Scenario: Code longer than a reader is handed

- **WHEN** the caret of a code field of several hundred thousand characters moves onto the next page of its text
- **THEN** the caret's last place is reported counted in that page, over a text that does not reach it, and then the move, so a reader that speaks what lies between two reports speaks what the caret moved over

#### Scenario: Over a fold

- **WHEN** the caret of a code field stands on the header of a folded region of 500 lines, and moves down to the line under the fold
- **THEN** what lies between the two reports is the rest of the header and the start of that line, and none of the 500 lines, and moving back up says the same

#### Scenario: Another file opened while the keyboard is elsewhere

- **WHEN** the caret of a code field stands on line 21, the field is given another text while another control holds the keyboard, and the person then goes into the field and moves the caret down a line
- **THEN** no text-changed event is reported, the caret's place is reported counted in the new text over a text that does not reach it, and what lies between that report and the next is line 21 of the new text

#### Scenario: A slider's value

- **WHEN** the accessibility tree of a Photon window holding a slider at 40% is dumped on Android
- **THEN** the slider's content description is its name, and its state description is "40%"

#### Scenario: Moving through a sheet

- **WHEN** the active cell of a sheet moves from one that holds 5 to one that holds 7, and its formula bar shows the 7
- **THEN** no text-changed event is reported, for the sheet's surface or for the formula bar

#### Scenario: An emoji replaced by another

- **WHEN** a field's text goes from "a😀b" to "a😁b"
- **THEN** the change starts at 1, and two code units go and two come
