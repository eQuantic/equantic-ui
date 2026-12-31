## Why

Closes #1125, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). In a file with
four levels of blocks a person counts spaces to find which brace closes which one, and in `Add(all[Next(one)])` counts
the brackets. An IDE draws both: a thin line down each level of the indentation, and each pair of brackets in the colour
of its depth. The editor had neither.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- `CodeEditor` draws a guide at every step of the indentation, an empty line's included, and the one of the block the
  caret is in stronger. `ShowIndentGuides = false` draws none.
- It colours each pair of brackets by how deep it is, in three colours that repeat, and a bracket that closes nothing in
  a fourth. `ColorBrackets = false` leaves them as the grammar has them.
- Both are on by default, and need no provider: they are read from the text and the language's rules, so they work in
  every language the editor knows and in one an app registers.
- `CodeBlock` has both, off until asked for (`ShowIndentGuides`, `ActiveGuideLine`, `ColorBrackets`).
- A language says which pairs nest (`CodeLanguageRules.ColoredBrackets`) and whether its blocks end by indentation alone
  (`BlocksEndByIndentation`), as Python's do.
- A theme gives the four colours as it gives every other one of the code's, by `CodeTokenKind`. The default ones read at
  4.5:1 or more on the code's surface in every theme the SDK ships.
- An app that draws an editor of its own reads the same guides (`CodeIndentGuides`) and the same colours
  (`CodeHighlighter.TokensFor`).

## Capabilities

### New Capabilities

- `code-structure`: which guides stand on a line, which block a line is in, which colour a bracket has, and how an editor
  draws them.

### Modified Capabilities

None.

## Impact

- `CodeTokenKind` gains four members at its end. A theme that answers `Code(kind)` itself is asked for them too.
- `CodeHighlighter.TokensFor` gains an optional parameter, so its signature changes.
- An editor looks different after the upgrade: it has guides and coloured brackets.
- A diff, a Markdown fence and a spreadsheet's formula keep the look they had.
