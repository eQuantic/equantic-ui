# code-formatting Specification

## Purpose
Formatting the document or the selection with the formatter an app hands the editor, on both targets and with VS
Code's keys: what is asked, how its answer is narrowed to what differs and written as one undo step, and how the
caret, the folds and the view stay on the code they were on.

## Requirements

### Requirement: ⇧⌥F formats the document

`CodeCommand.FormatDocument`, ⇧⌥F in both conventions, SHALL ask the `ICodeFormattingProvider`s in order for the
edits that format the whole document, with the editor's tab size and whether it indents with spaces, and write those
of the first that answers as one undo step. The key SHALL be claimed only when the editor can be edited and a
provider was given. A provider that fails SHALL be reported through `Failed`, and the next one asked. On a Mac, where
⌥ makes a key type a character of its own, the code SHALL hear the key before the platform's text input does, and an
app's own chord around the editor before the code.

#### Scenario: One undo

- **WHEN** a badly indented document is formatted and ⌘Z is pressed once
- **THEN** the text is as it was

#### Scenario: Already formatted

- **WHEN** the provider answers no edits
- **THEN** nothing is written and there is no step to undo

#### Scenario: Not its language

- **WHEN** the first provider answers null and the second answers edits
- **THEN** the second's are written

#### Scenario: A read-only editor

- **WHEN** ⇧⌥F is pressed in a read-only editor
- **THEN** no provider is asked and the key is not claimed

#### Scenario: In a window on a Mac

- **WHEN** ⇧⌥F is pressed in a code editor Photon draws on macOS
- **THEN** the document is formatted, and no "Ï" is typed

#### Scenario: A chord of the app's on a Mac

- **WHEN** an app binds ⇧⌥F around the editor and it is pressed with the caret in the code, in a window on macOS
- **THEN** the app's action runs and the document is as it was, as in a browser

### Requirement: ⌘K ⌘F formats the selection

`CodeCommand.FormatSelection`, ⌘K ⌘F on an Apple keyboard and Ctrl+K Ctrl+F elsewhere, SHALL ask for the edits of each
selection, those that touch as one, and of the caret's line where a selection is empty, and write them all as one
undo step. Where the edits answered for two of them meet, as they do for two selections of a line a formatter answers
whole, it SHALL ask again about the range the two span, and write that answer in their place. The second key SHALL be the
chord's own though alone it opens the find bar.

#### Scenario: Two selections

- **WHEN** two methods are selected with two carets and formatted
- **THEN** both are formatted, nothing between them changes, and one ⌘Z brings both back

#### Scenario: The find bar's key

- **WHEN** ⌘K and then ⌘F are pressed with the keyboard in the code
- **THEN** the selection is formatted and the find bar stays closed, and ⌘F alone opens it

#### Scenario: Two selections of one line

- **WHEN** two names of a line are selected with two carets, and the formatter answers whole lines
- **THEN** it is asked about each, then about the range from the first to the second, and the line is written once

#### Scenario: No selection

- **WHEN** nothing is selected
- **THEN** the caret's line is formatted

### Requirement: The caret, the folds and the view stay on their code

After a formatting the caret SHALL stand on the text it stood on, its line at the height of the view it was at, and
what was folded SHALL be folded still, whether the provider answered small edits or the whole text again.

#### Scenario: The whole text again

- **WHEN** the caret is inside `total` on line 40 and the provider answers one edit with the whole text formatted
- **THEN** the caret is inside the same `total`, wherever its line went

#### Scenario: A folded method

- **WHEN** a folded method is formatted, its hidden lines written again and one of them taken out
- **THEN** the method is folded still, and every line outside it shows

### Requirement: What cannot be written is dropped

An answer to a text that changed meanwhile SHALL be dropped. Edits that overlap or fall outside the document SHALL
write nothing and be reported through `Failed`.

#### Scenario: An edit while the provider works

- **WHEN** a character is typed before the provider answers
- **THEN** the answer is dropped and the character stands
