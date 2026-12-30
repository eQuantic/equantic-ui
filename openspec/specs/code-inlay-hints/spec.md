# code-inlay-hints Specification

## Purpose
What the code leaves unsaid, drawn inside its line on both targets: which hints a language service answers, when it
is asked and dropped, how a hint moves with the text as a person types, and why the caret, the selection, the
clipboard, a find and a screen reader never meet one.

## Requirements

### Requirement: What a service says stands inside the line

The editor SHALL draw each hint its `InlayHintProviders` answer at the hint's position, in the code's own row, and SHALL
move what follows it on the line along by whole cells: the label's at nine tenths of the code's size, one of room, and
one more on each side the hint asks for (`SpaceBefore`, `SpaceAfter`). A tab after a hint SHALL keep the width it had
without it. The label SHALL read at 4.5:1 or more over its wash in every theme. It SHALL be cut to one line of 43
characters, and one with nothing to show SHALL be left out. An editor's widest line SHALL count its hints.
The light bulb SHALL stand over no hint. `ShowInlayHints = false` SHALL draw none and ask nothing.

#### Scenario: A parameter's name

- **WHEN** the line is `Add(1)` and a provider answers `amount:` at column 4
- **THEN** the row reads `Add(`, the hint, `1)`, and `1` stands as many cells further as the hint takes

#### Scenario: A tab after a hint

- **WHEN** a hint stands at column 1 of a line whose second character is a tab
- **THEN** the tab takes as many cells as it does with no hint

#### Scenario: Turned off

- **WHEN** `ShowInlayHints` becomes false
- **THEN** no hint is drawn and no provider is asked

### Requirement: The caret, the pointer and the selection pass a hint by

A hint SHALL be no text: the caret SHALL have one place at its column, the document, a copy, a find and what a screen
reader hears SHALL not hold it. The caret at its column SHALL stand by the text the hint is about: after a `Parameter`
hint, and after any other whose column follows white space, starts the line, or follows a bracket or a sign with a name
after it, and before every other. Several at one column SHALL be drawn in the order they were answered, and the caret
SHALL stand after the last one about what follows. A press on a hint SHALL put the caret at its column, and a pointer
resting on one SHALL be over no character. A selection's band and a mark SHALL run from where their first character is
drawn to where their last one ends, so a hint at either end is left out and one inside is covered. So is one at the end
of a line whose break is selected with its text, and a hint a selection covers SHALL be drawn in the ink its text takes.

#### Scenario: The arrows step over it

- **WHEN** the line is `Add(1)`, a parameter's hint stands at column 4, the caret is at column 3 and → is pressed twice
- **THEN** the caret stands at column 4, drawn after the hint, and then at column 5

#### Scenario: A type after a name, and one before it

- **WHEN** a `Type` hint stands after `total` in `var total = 1`, and another before `x` in `(x) => x`
- **THEN** the caret at the first is drawn before the hint, by `total`, and at the second after it, by `x`

#### Scenario: A press on it

- **WHEN** a hint at column 4 is pressed, on either half
- **THEN** the caret is at column 4

#### Scenario: A copy across it

- **WHEN** `Add(1)` is selected whole, with a hint inside, and copied
- **THEN** the clipboard holds `Add(1)`

#### Scenario: The bracket beside it

- **WHEN** the caret is by the bracket of `Add(1)` and a hint stands after it
- **THEN** the box around the bracket is one cell wide

### Requirement: The service is asked about what is in view

Every provider SHALL be asked, and their hints joined, in the providers' order at one place. They SHALL be asked when a
document opens and when `Check` is called, once 50 ms have passed, 300 ms after the last edit, and once a view that
shows lines not asked about has rested 50 ms, about the lines in view and as many on each side as the view holds, 30 at
the least. A view that moves while an edit's 300 ms go by SHALL not shorten them. With no view known the whole document
SHALL be asked about. A server SHALL ask none, so a page it writes twice holds the same document. The hints held SHALL be those of the lines last
asked about: an answer replaces them all, and one about a text edited since SHALL not be taken. A provider that throws
SHALL be reported (`Failed`) and count as answering none.

#### Scenario: A page a server writes

- **WHEN** a server writes a page with an editor whose provider has hints for its lines
- **THEN** the document holds none of them and the provider is not asked, and it is once the page is in the browser

#### Scenario: A scroll within what was asked

- **WHEN** the view moves by one line
- **THEN** no provider is asked

#### Scenario: A scroll past it

- **WHEN** the view moves to lines not asked about and rests
- **THEN** the providers are asked about those lines, and what shows stays until they answer

#### Scenario: A key brings its caret back into view

- **WHEN** a key is typed with the caret out of view, and the view goes back to it
- **THEN** the providers are asked 300 ms after the key, about the lines in view by then

#### Scenario: Typing without a pause

- **WHEN** keys are typed less than 300 ms apart
- **THEN** the providers are asked once, after the last

### Requirement: The hints move with the text until the next answer

An edit SHALL move the hints after it and SHALL take away the ones inside what it replaces. At the column of a hint
about the text before it, a name typed SHALL go before the hint, and anything else after it. At that of one about the
text after it, what is typed SHALL go after the hint, and white space alone before it. Another document SHALL have none
until its answer.

#### Scenario: A name with a type is typed on

- **WHEN** a type's hint stands after `x` and `y` is typed at the caret there
- **THEN** the line reads `xy` and then the hint

#### Scenario: An argument moves to a line of its own

- **WHEN** a parameter's hint stands before an argument and Enter is pressed there
- **THEN** the hint is on the next line, before the argument
