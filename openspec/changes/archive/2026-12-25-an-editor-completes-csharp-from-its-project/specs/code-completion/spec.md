## MODIFIED Requirements

### Requirement: A commit character accepts first

A character the selected entry commits on SHALL accept it and then be typed after it. With no word typed, only an entry its
provider preselected, or one a key or the pointer moved to, SHALL be accepted by a character: the list's first is selected because it is
first. An input method's composition SHALL come out of the document before the entry is accepted.

#### Scenario: A dot after a class

- **WHEN** `Con` is typed, the list selects `Console`, which commits on `.`, and `.` is typed
- **THEN** the text reads `Console.`

#### Scenario: A dot an input method commits

- **WHEN** `Con` is typed, an input method composes `s` after it and commits `.`
- **THEN** the text reads `Console.`

#### Scenario: A range

- **WHEN** `a.` opens a list whose entries commit on `.`, and `.` is typed
- **THEN** the text reads `a..`

#### Scenario: What the place expects

- **WHEN** a list opens with no word typed on an entry its provider preselected, which commits on `.`, and `.` is typed
- **THEN** the entry is accepted, with the dot after it

#### Scenario: An entry the pointer selected

- **WHEN** `a.` opens a list, the pointer selects an entry that commits on `.`, and `.` is typed
- **THEN** that entry is accepted, with the dot after it, as it is when an arrow selected it

### Requirement: A trigger character asks its provider alone, from after it

A character a provider declares in `TriggerCharacters` SHALL open a list that asks that provider only,
for the word that starts after the character. Where every answer to it is empty, a word typed
meanwhile SHALL open its own list, as it does when it is typed after the answer.

#### Scenario: A dot after a name

- **WHEN** a provider declaring `.` offers `Theme` and `Route`, another declaring nothing is also
  given, and `context.` is typed
- **THEN** only the first is asked for the dot, at the column after it, and the list shows `Route`,
  `Theme`

#### Scenario: A word typed before an empty answer

- **WHEN** a space declared by a provider is typed, `va` is typed before it answers, and it answers
  with nothing
- **THEN** the providers are asked for `va`

### Requirement: The list's keys are its own while it shows

While a list shows, ↓ and ↑ SHALL move its selection round from the last entry to the first, the page
keys SHALL move it a page and stop at either end, Tab SHALL accept the selected entry, Enter SHALL
accept it only when accepting changes the text, and Escape SHALL close the list and nothing else. In a
list a space opened, Enter SHALL accept only an entry that was asked for, with a word typed, by moving
to it or by its provider, which preselected it, and otherwise end the line. With
one entry showing, an arrow SHALL move the caret. Every key but Tab and Escape, the list's own and
⌃Space among them, SHALL arm the trap on Tab again.

#### Scenario: A word typed out in full

- **WHEN** `int` is typed and the list shows `int` and `interface`, and Enter is pressed
- **THEN** the line ends, and the list closes

#### Scenario: A line broken after a space

- **WHEN** a space opens a list, and Enter is pressed with no word typed
- **THEN** the line ends and the list closes, and Tab in its place accepts the entry selected

#### Scenario: Escape twice

- **WHEN** a list shows and Escape is pressed twice
- **THEN** the first closes the list and is claimed, and only the second releases the trap on Tab

#### Scenario: A list asked for after Escape

- **WHEN** Escape is pressed with no list, ⌃Space opens one, Escape closes it, and Tab is pressed
- **THEN** Tab indents, since a key was pressed after the Escape that released the trap

### Requirement: One entry is listed once

Offers of one label and one inserted text SHALL be listed once, as the first provider's copy that
matches the word, so that a copy that does not match hides none that does. An offer is the entry it was
answered as, whatever its provider resolves it to. An offer that inserts a
snippet SHALL be another entry than one that inserts text, whatever the text reads.

#### Scenario: Two providers offering Column

- **WHEN** the first provider's `Column` filters by `zzz`, the second's by its label, and `Col` is typed
- **THEN** `Column` is listed once, the second provider's

#### Scenario: A snippet named like a keyword

- **WHEN** an editor is given the keywords and a snippet named `for`, and `for` is typed
- **THEN** the keyword `for` and the snippet `for` are both listed

#### Scenario: A copy that lands after a resolve

- **WHEN** an arrow moves to `Total`, its provider resolves it to write `Total()`, and another provider
  then answers with `Total`
- **THEN** `Total` is listed once, still selected, and accepting it writes `Total()`

## ADDED Requirements

### Requirement: An entry whose text its provider says late is written whole

An item that says it is written once resolved SHALL NOT be written before its provider resolved it. Accepted before that, it
SHALL be written when the answer arrives, as one step, and the session SHALL say so to the view, whose app hears of the edit. A
text typed, another entry selected or the list closed meanwhile SHALL leave it unwritten. A failed answer SHALL write nothing,
and accepting the entry again SHALL ask again. No character SHALL accept such an entry before it is resolved.

#### Scenario: Enter before the answer

- **WHEN** Enter is pressed on an entry still being resolved, and its provider then answers with the text it writes
- **THEN** the word is replaced by that text once, and one undo gives the word back

#### Scenario: The person goes on

- **WHEN** Enter is pressed on an entry still being resolved, and a letter is typed, an arrow or the pointer selects another, or
  Escape closes the list before the answer arrives
- **THEN** the answer writes nothing
