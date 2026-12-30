## ADDED Requirements

### Requirement: What an editor offers and explains stands whole past its edge

The completion list, the list of code actions, the hover card, the message that nothing was found and the
signature panel SHALL be drawn over the page, outside every scroller, clip and transform around the editor,
and SHALL take the presses and the pointer where they stand, whatever the page has there. The room each is
placed in SHALL be the window's, less the inset an anchored panel keeps from its edges. On the web they SHALL
stay where they are in the document, so what the editor's field names and points at is what it is without this,
and in a browser with no layer over the page they SHALL stay inside the editor's view. In a dialog they SHALL
stand over the dialog.

The first frame a list or a note is seen in SHALL be placed for the window as it is, on both targets.

#### Scenario: An editor of one line at its default height

- **WHEN** the list, the card and the panel are each shown in an editor of one line at its default height, in the
  middle of a page
- **THEN** each stands whole inside the window, against its line, and takes a press at every point of its height

#### Scenario: Over a control of the page

- **WHEN** a list of an editor stands over a button, a field and another editor of the page, and is pressed there
- **THEN** the list takes the press, and none of the three does

#### Scenario: In a dialog

- **WHEN** a list is shown in an editor at the foot of a dialog shorter than the window
- **THEN** the list stands whole over the dialog, past its edge

### Requirement: A note leaves with its line

While no part of the line a list or a note belongs to is in sight, scrolled out of the editor's view or out of a
scroller around the editor, it SHALL NOT be drawn and SHALL take no key and no press. It SHALL show again as the line
comes back, with what it held. While its line is in sight it SHALL follow it, whatever moves it.

#### Scenario: A page scrolled under an open list

- **WHEN** a list shows and the page around the editor is scrolled until the caret's line has left the window, and then
  back
- **THEN** the list moves with its line, is not drawn while the line is out of sight, and shows again with the same entry
  selected

#### Scenario: An editor in a scroller

- **WHEN** a card shows for a word, and a scroller around the editor cuts the word's line away
- **THEN** no card is drawn over the page

#### Scenario: An editor in a scroller that moves sideways

- **WHEN** a list shows in an editor of a board of columns, and the board is scrolled until that column has left it
- **THEN** no list is drawn, and ↓ moves the caret

### Requirement: A press lands where it is drawn, whatever scale the editor is drawn at

A code editor drawn at another size than it is laid out at SHALL take a press, a drag, a release and a resting pointer at
the line and the column drawn under the point, on both targets.

#### Scenario: An editor drawn at half its size

- **WHEN** a `CodeEditor` stands under a scale of a half, and a person presses on the third column of its second line
- **THEN** the caret stands there, and not in the line and column that point would fall on at full size
