## Why

Closes #1121, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). A person
reading code in the editor cannot see where else the name under the caret is used, and to rename it they replace
its text, which takes every other thing of that name with it. VS Code and Rider answer both from the language
service, and an IDE built on the SDK has one.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- The other places the name at the caret stands in the document are washed once the caret rests, a place that
  writes it apart from one that reads it. They come from `OccurrenceProviders` (`ICodeOccurrenceProvider`, LSP's
  `documentHighlight`), and when none answers from the text: the same word, whole and in the same case.
  `HighlightOccurrences = false` turns them off.
- F2 renames the name at the caret, when the app hands `RenameProviders` (`ICodeRenameProvider`, LSP's
  `prepareRename` and `rename`). A field opens under the name with the name in it, Enter applies what the provider
  answers as one undo step, and Escape gives the code back.
- A provider that refuses says why, in a card at the caret, and nothing is written.
- The edits a rename makes in other documents are handed to the app through `OnEditRequested`, which owns those
  documents, as `OnOpenRequested` hands it a place in one.
- An app that draws an editor of its own drives both from the controller: `Editor.Occurrences` and
  `Editor.Rename`.

## Capabilities

### New Capabilities

- `code-occurrences`: the places of the symbol at the caret, who answers them, when they are asked and dropped,
  and how they are drawn.
- `code-rename`: renaming the symbol at the caret, from the key to the edit.

### Modified Capabilities

None. The keymap gains `CodeCommand.Rename` on F2, which `code-keymap` already reads from the table.

## Impact

- The code engine gains two sessions, two provider interfaces and the edit a provider answers with
  (`CodeTextEdit`, `CodeDocumentEdit`), all in the contract.
- `CodeEditor` gains `OccurrenceProviders`, `HighlightOccurrences`, `RenameProviders` and `OnEditRequested`.
- An editor with no provider now washes the occurrences of the word at the caret, which it did not. A screen
  that does not want it sets `HighlightOccurrences = false`.
- The strings a rename speaks are added in every language the SDK speaks.
