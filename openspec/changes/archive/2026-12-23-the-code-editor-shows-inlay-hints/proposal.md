## Why

Closes #1124, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). `Add(1, true)`
does not say what the 1 and the true are, and `var total = Sum(lines)` does not say what a total is. A language service
knows both, and an IDE draws them inside the line. The editor had nowhere to be told, and the plan's third section kept
a place for it: cells the line's map injects.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- `InlayHintProviders` (`ICodeInlayHintProvider`, LSP's `inlayHint`) says what stands in the line that nobody wrote: a
  parameter's name before its argument, a type after a name. `ShowInlayHints = false` hides them.
- A hint is drawn in the code's own row, quieter and a little smaller than the code, and what follows it on the line
  moves along. It reads at 4.5:1 or more over its wash in every theme.
- It is no text. The arrows step over it, a press on it puts the caret beside it, a selection's band and a mark leave it
  out at their ends, and a copy, a find and a screen reader never meet it.
- The caret stands by the text a hint is about: after a parameter's name, before the type said after a name.
- The hints move with the text as a person types, until the next answer.
- The providers are asked about the lines in view and a page around them, so a long file costs what a short one does.
- An app that draws an editor of its own drives this from the controller: `Editor.InlayHints`.

## Capabilities

### New Capabilities

- `code-inlay-hints`: what a language service says inside a line, when it is asked and about which lines, how a hint
  takes its place in the row, and how the caret, the pointer, the selection and the clipboard pass it by.

### Modified Capabilities

None.

## Impact

- The code engine gains a session, a provider interface, the hint it answers with and its kind, all in the contract.
- `CodeLineCells`, the map from a column to its cell, takes the hints of its line. With none it answers what it did.
- `CodeEditor` gains `InlayHintProviders` and `ShowInlayHints`.
- An editor given no provider draws and asks what it did before, and a diff's side, a spreadsheet's cell and a formula
  bar have no hints.
