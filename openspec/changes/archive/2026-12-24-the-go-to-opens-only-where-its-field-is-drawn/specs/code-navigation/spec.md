## ADDED Requirements

### Requirement: A host that draws no go-to field

A host SHALL say whether it draws the go-to field and the message that nothing was found (`CodeGoTo.HasField`), and the
ready-made `CodeEditor` SHALL say that it does. Where the host draws none, `GoToLine` and `GoToSymbol` SHALL do nothing
and their keys SHALL be left to the host. Several places answered SHALL NOT be listed there: the first the caret does not
stand in SHALL be gone to as a single answer is, all of them held for `NextReference` and `PreviousReference`. With none
found, nothing SHALL be held for Escape to clear. A diff, and a sheet whose cell is being edited, SHALL be drawn again
when an answer moves the caret.

#### Scenario: The chord in a diff

- **WHEN** ⌃G is pressed in the modified side of a `CodeDiff` and `1` is typed
- **THEN** no field opened, the app around the diff was offered the chord, and the `1` is in the code

#### Scenario: The chord in a cell being edited

- **WHEN** a cell is being edited, or the name box typed into, Ctrl+Shift+O is pressed and a character typed
- **THEN** the character is in the cell, or in the name box

#### Scenario: Several implementations in a diff

- **WHEN** a diff's editor has a definition provider that answers two implementations and ⌘F12 is pressed
- **THEN** the caret stands at the first, and F4 goes to the second

#### Scenario: An answer that arrives after the key, in a diff

- **WHEN** ⌘F12 is pressed in a diff's modified side and the provider answers two places a moment later, the first in a
  folded run
- **THEN** the diff is drawn again with the run open and the caret at the first, with no key or press after the answer

#### Scenario: A declaration in a diff

- **WHEN** the caret stands on the declaration of `total`, the first of its four references, and F12 is pressed
- **THEN** the caret stands at the second, the first use, and F4 goes to the third

#### Scenario: Nothing found in a diff inside a dialog

- **WHEN** F12 finds nothing in a diff inside a dialog and Escape is pressed
- **THEN** the dialog closes
