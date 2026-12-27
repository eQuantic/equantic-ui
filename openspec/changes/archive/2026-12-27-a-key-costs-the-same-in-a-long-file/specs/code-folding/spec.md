# Spec delta

## ADDED Requirements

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
