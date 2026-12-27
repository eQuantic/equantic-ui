## MODIFIED Requirements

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
