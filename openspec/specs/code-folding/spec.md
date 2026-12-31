# code-folding Specification

## Purpose
How a code editor folds its regions, on both targets and with VS Code's keys: the regions a language service answers, or the indentation's, joined as VS Code joins them; the chevrons in the gutter and the marker after a folded header; the seven commands in both conventions; and a fold that never hides what is worked on, carried through every edit.

## Requirements

### Requirement: The regions

`CodeEditorController.Folding` SHALL ask every `ICodeFoldProvider` in its `Providers` once the text has rested for
its delay. When there is none it SHALL ask what the language folds by (`ICodeLanguage.Folds`), and for a language that
says nothing the indentation's provider, which measures an indentation in the columns it is drawn across, a tab to its
stop. The answers SHALL be joined, ordered by their start
line, one region kept for each start line (the one reaching furthest), a region that crosses another dropped,
and a region of no line under its header dropped. An answer that comes after the text changed again SHALL be
dropped, and so SHALL an answer in which a provider failed, the regions and what is folded staying as they were.
An editor whose grid brings rows of its own (a diff's side), or whose folding is turned off
(`CodeFolding.Enabled`, which a spreadsheet's cell entry turns off), SHALL hide nothing, and its fold commands SHALL
claim no key.

#### Scenario: The indentation's regions

- **WHEN** a document reads `class A`, `{`, `    void B()`, `    {`, `        x();`, `    }`, `}` and no provider is given
- **THEN** the regions start on lines 1 and 3, counted from 0, at each `{` the lines under it are indented from,
  the first ending on line 5 and the second on line 4

#### Scenario: Two regions on one line

- **WHEN** a provider answers lines 2 to 5 and lines 2 to 8
- **THEN** one region starts on line 2, and it ends on line 8

#### Scenario: The headings of a README

- **WHEN** a document of Markdown reads `# A`, `text`, `## B`, `text`, `# C` and no provider is given
- **THEN** the regions start on lines 0 and 2, counted from 0, and both end on line 3
- **AND** a `#` in a fence or in a comment starts none, and a fence in a comment opens nothing

### Requirement: Folding and unfolding

`Fold` SHALL fold the innermost region holding the caret's line that is open, `Unfold` SHALL unfold the innermost
folded one, `FoldRecursively` and `UnfoldRecursively` SHALL do the same to it and every region inside it,
`ToggleFold` SHALL fold or unfold it, `FoldAll` SHALL fold every region and `UnfoldAll` SHALL unfold them all. A
folded region SHALL keep its header line and hide the lines under it, and the caret SHALL step over them.

#### Scenario: Fold the method the caret is in

- **WHEN** the caret stands on line 4 of the document above and ⌥⌘[ is pressed
- **THEN** line 4 is hidden, lines 3 and 5 show, ↓ from line 3 goes to line 5, and ⌥⌘] shows line 4 again

#### Scenario: Fold all

- **WHEN** ⌘K ⌘0 is pressed
- **THEN** both regions are folded, lines 2 to 5 are hidden, and ⌘K ⌘J shows them all

### Requirement: The gutter and the marker

The gutter SHALL show a chevron beside every line that starts a region, pointing down while it is open and right
while it is folded, and a press on it SHALL toggle the region. It SHALL be a button for assistive technology,
named by the lines it folds and saying whether it is expanded. A folded header SHALL show `⋯` after its text, and
a press on it SHALL unfold the region, line numbers shown or not. A press on either SHALL leave the keyboard with
the code.

#### Scenario: A press on the chevron

- **WHEN** the chevron beside line 1 is pressed
- **THEN** lines 2 to 5 are hidden, the chevron points right and says it is collapsed, and line 1 shows `⋯`
- **AND** the keys of the editor still reach the code

### Requirement: A fold never hides what is worked on

The regions and the folded ones SHALL be carried through every edit until the next answer, a folded region
whose start line is kept staying folded when it arrives unless it would hide a line a selection ends on. An edit
that changes a hidden line SHALL unfold the regions hiding it, a formatting's aside, which SHALL leave folded what is
folded and not hide a line a selection ends on. An undo of a formatting is an edit like any other. A region whose
header line is removed or joined to the line above SHALL go, and a selection that moves into a hidden line SHALL unfold the regions hiding it. A
command that folds a region over an end of a selection SHALL put that end at the end of the region's header, the
other end where it was. When what is folded changes, the line at the top of the view SHALL stay at its top. A copy or a cut
across a folded region SHALL take its hidden lines.

#### Scenario: Going to a hidden line

- **WHEN** the region starting on line 1 is folded and the caret is put on line 4
- **THEN** the region unfolds and line 4 shows

#### Scenario: A line inserted above

- **WHEN** the region starting on line 1 is folded and a line is inserted above line 0
- **THEN** the region starts on line 2 and lines 3 to 6 are hidden

#### Scenario: Folding over the caret

- **WHEN** the caret stands on line 4 and ⌥⌘[ folds the region starting on line 3
- **THEN** the caret stands at the end of line 3

#### Scenario: An answer that would hide the caret

- **WHEN** a region is folded and the next answer gives its start line a region reaching the caret's line
- **THEN** that region arrives open

#### Scenario: Copying across a fold

- **WHEN** the region starting on line 1 is folded, lines 1 to 6 are selected and copied
- **THEN** the text copied holds lines 1 to 6, the hidden ones among them

#### Scenario: A formatting

- **WHEN** the region starting on line 1 is folded, the caret is on line 0 and the document is formatted, line 4 with it
- **THEN** the region is folded still

### Requirement: The keys of folding

The defaults SHALL bind `Fold` and `Unfold` to ⌥⌘[ and ⌥⌘] on Apple and Ctrl+Shift+[ and Ctrl+Shift+] elsewhere,
`FoldRecursively` and `UnfoldRecursively` to ⌘K ⌘[ and ⌘K ⌘], `ToggleFold` to ⌘K ⌘L, `FoldAll` to ⌘K ⌘0 and
`UnfoldAll` to ⌘K ⌘J, Ctrl standing for ⌘ elsewhere. With no region to act on they SHALL claim nothing.

#### Scenario: No region at the caret

- **WHEN** the caret stands on line 0 of the document above and ⌥⌘[ is pressed
- **THEN** the key is not claimed

#### Scenario: The bracket's key with Option

- **WHEN** ⌥⌘[ is pressed on a US keyboard, where the key types `“`, and on a German one, where it is ⌥⌘5
- **THEN** the region at the caret folds on both

### Requirement: A key asks nothing of the folds of the rest of the file

An edit that moves no line SHALL leave every region as it is, whatever the number of carets, and SHALL only unfold the
regions hiding the line it is on. `CodeFolding.RegionsIn` SHALL answer the regions whose header is on the lines asked
for, `CodeFolding.FoldedRegions` the folded ones whose header shows, and a `CodeEditor` SHALL hand its block those
alone: the regions of the lines a build draws, and the folded ones.

#### Scenario: A key at a hundred carets

- **WHEN** a letter is typed at a hundred carets of a file with a thousand regions
- **THEN** the regions are the same ones as before the key, and nothing says they changed

#### Scenario: A replacement on a hidden line

- **WHEN** a region is folded and a word of a line it hides is replaced from the find bar, the caret on another line
- **THEN** the region unfolds, and every other region is as it was

#### Scenario: A view of a long file

- **WHEN** an editor 300 pixels high opens a file of a thousand regions, one far below the view folded
- **THEN** its block is handed the regions of the lines it draws and the folded one

#### Scenario: What an app does with no key

- **WHEN** an app writes, undoes or moves the caret through the editor's controller, with folding on or off
- **THEN** the code is drawn again at the next frame, as it is for a key

### Requirement: The folds of a file of settings

TOML and INI SHALL fold a section, from the line that names it to the last one that says something before the next section. TOML SHALL
fold what is indented too, and a line SHALL start one region alone. YAML SHALL fold by indentation, where the item of a list is deeper
than a key at its own column.

#### Scenario: A section with a comment after it

- **WHEN** a file of INI reads `[a]`, `b = 1`, an empty line and `[c]`
- **THEN** one region goes from line 0 to line 1, counted from 0

#### Scenario: A list right under its key

- **WHEN** a file of YAML reads `on:`, `- push`, `- pull` and `jobs:`, all at the edge of their lines
- **THEN** one region goes from line 0 to line 2, and none starts on `- push`
