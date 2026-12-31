## MODIFIED Requirements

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
