# code-find Specification

## Purpose
How a code editor finds and replaces, on both targets and with VS Code's keys: what a search asks for, by text, by
whole word or by a regular expression in .NET's syntax; the bar that counts the matches, steps through them and says
why a pattern cannot be searched; what a replacement writes, one match at a time or all as one undo step; and the
session an app drives with no key, drawn and told as a key's edit is.

## Requirements

### Requirement: What is looked for

A `CodeSearch` SHALL hold the text looked for and whether its case matters, whether it must be a whole word and
whether it is a regular expression. The case SHALL be ignored unless `MatchCase`. A whole word SHALL be a match
that cuts no word at either edge. A regular expression SHALL be .NET's syntax on every target. The matches SHALL
be in document order and never overlap, and an empty text SHALL match nothing.

#### Scenario: Whole word in plain text and in a pattern

- **WHEN** `item` is looked for as a whole word in `item items item2 (item)`, and then `it\w*m`
- **THEN** both find the first word and the one in the parentheses, and nothing else

#### Scenario: A match that cuts a word lies over one that does not

- **WHEN** `bar bar` is looked for as a whole word in `xbar bar bar`, as text and as a pattern, and `it|item` in
  `item`
- **THEN** the first two find the last two words, and the third finds the whole word

#### Scenario: The line's ends

- **WHEN** `^\w+` is looked for in a document of three lines
- **THEN** it matches the first word of every line

#### Scenario: A pattern across lines

- **WHEN** `\{\n\s*\}` is looked for in a document where a brace opens on one line and closes on the next
- **THEN** the match runs from the opening brace to the closing one

### Requirement: A pattern that cannot be searched says why

A `CodeSearch` whose pattern does not parse, or that its target cannot run, SHALL answer the reason in `Error`
and match nothing. It SHALL throw from no search and no build. The bar SHALL show the reason under its field.

#### Scenario: A group left open

- **WHEN** `(a` is typed in the bar with the regular expression on
- **THEN** nothing is marked, the bar shows .NET's message for it, and typing `)` marks the matches

### Requirement: Walking the matches

Going to the next match SHALL select the first one after the selection, and after the last SHALL go on from the
first; going to the one before SHALL be the same backward. A step from an empty match SHALL leave it. Each step
SHALL bring the match into view and unfold what hides it.

#### Scenario: Empty matches

- **WHEN** `^` is looked for in three lines with the caret at the document's start, and the next match is asked
  twice
- **THEN** the caret is on the second line, then on the third

### Requirement: Opening the find

`Find` SHALL open the bar with its field focused and its text selected, and `FindReplace` the same with the
replace field shown. A selection on one line SHALL be what is looked for, escaped when a regular expression is
on. Closing SHALL give the code the keyboard back and leave the selection where it is.

#### Scenario: From a selection

- **WHEN** `a.b` is selected and `Find` runs with the regular expression on
- **THEN** the field holds `a\.b`, and its one match is the selection

### Requirement: Replacing one match

Replacing SHALL write over the match the selection is on and select the next match after what was written. With
the selection on no match it SHALL select the next one and write nothing. In a regular expression the
replacement SHALL read .NET's substitutions, and `\n`, `\t` and `\\` as a line break, a tab and a backslash. In
plain text it SHALL be written as it is. A read-only editor SHALL replace nothing.

#### Scenario: A pattern's groups

- **WHEN** `(\w+)\.Name` is replaced with `Name($1)` twice over `a.Name b.Name`, the caret at the start
- **THEN** the first press selects `a.Name` and the second writes `Name(a) b.Name` and selects `b.Name`

#### Scenario: A replacement that holds the text looked for

- **WHEN** `a` is replaced with `aa` until no press writes, over `a a`
- **THEN** each `a` that was there is replaced once before the walk wraps to what was written

### Requirement: Replacing every match

Replacing all SHALL write over every match found before it wrote, as one undo step, and SHALL leave the caret
where it was carried. However many matches there are, the text SHALL be the same as replacing each of them.

#### Scenario: One step back

- **WHEN** `total` is replaced by `sum` in twelve places and undone once
- **THEN** the document and the selections are the ones before the replacement

#### Scenario: Thousands of matches

- **WHEN** 50,000 matches over 50,000 lines are replaced at once
- **THEN** `Changed` is raised once, with one edit over the stretch they span

### Requirement: The find's keys

Both conventions SHALL bind the find as VS Code does: ⌘F and ⌥⌘F, Ctrl+F and Ctrl+H elsewhere, F3 and ⇧F3, ⌘G
and ⇧⌘G on a Mac, the toggles on ⌥⌘C ⌥⌘W ⌥⌘R and Alt+C Alt+W Alt+R elsewhere, and ⌥Enter for every match
selected. They SHALL answer in the code and in the bar alike, and a binding an app changes SHALL change in both.
In the find field Enter SHALL go to the next match and ⇧Enter to the one before. In the replace field Enter
SHALL replace one, and ⌘Enter, Ctrl+Alt+Enter elsewhere, all.

#### Scenario: Two conventions

- **WHEN** Alt+C is pressed in the find field under the standard convention, and then under Apple's
- **THEN** the first turns match case on, and the second is left to the field, which types what the key types

#### Scenario: An editor with no bar

- **WHEN** Ctrl+F is pressed in the side of a `CodeDiff`, whose host draws no bar
- **THEN** the editor does not take the key, and the browser's own find opens

### Requirement: An app drives the find

Everything the bar does SHALL be a member of `CodeEditorController.Find`, which an app runs with no key. A step,
a selection of every match and a replacement that did something SHALL raise `Changed` once, and the ready-made
editor SHALL be drawn again and tell the app of the selection and of the text.

#### Scenario: A toolbar outside the editor

- **WHEN** an app's own button runs `Find.ReplaceAll()` on the editor's controller
- **THEN** the editor shows the new text, and `OnChanged` is called once with it

### Requirement: The bar

The bar SHALL say which match the selection is on and how many there are, or that there are none, in the
interface's language and as a polite live region. Each toggle SHALL be a button that says whether it is on. The
replace field and its buttons SHALL show only while replacing, and a read-only editor SHALL offer no replacement.

#### Scenario: A screen reader

- **WHEN** match case is turned on with the bar open
- **THEN** its button is exposed as pressed, and the count is announced as it changes
