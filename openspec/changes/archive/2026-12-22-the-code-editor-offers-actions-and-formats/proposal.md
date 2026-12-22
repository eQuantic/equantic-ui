## Why

Closes #1122, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). The editor
shows a problem and says what it is, and leaves the person to fix it by hand, though the language service that
found it knows the fix. Nor can it format: an IDE built on the SDK has a formatter and nowhere to hand it.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- A light bulb stands by the caret's line when `ActionProviders` (`ICodeActionProvider`, LSP's `codeAction`) have
  something to offer there. A press on it, or ⌘. (Ctrl+. elsewhere), lists the actions as the completion lists its
  entries, the fixes of the problems under the caret first. With nothing to offer, ⌘. says so at the caret.
- An action is a set of edits, written as one undo step, and may carry a callback of the app's. Its edits in other
  documents go to the app through `OnEditRequested`, as a rename's do.
- An action that cannot run where it is asked says why, dimmed in the list.
- ⇧⌥F formats the document and ⌘K ⌘F the selection, or the caret's line with none, when the app hands
  `FormattingProviders` (`ICodeFormattingProvider`, LSP's `formatting` and `rangeFormatting`). It is one undo step,
  and the caret and the view stay on the code they were on, a provider that answers the whole text again included.
- An app that draws an editor of its own drives both from the controller: `Editor.Actions` and
  `Editor.Formatting`.

## Capabilities

### New Capabilities

- `code-actions`: what a language service offers at the caret, when it is asked and dropped, how it is listed and
  how one is applied.
- `code-formatting`: formatting the document or the selection, from the key to the edit.

### Modified Capabilities

- `code-folding`: a formatting leaves folded what is folded, where any other edit of a hidden line unfolds it.

The keymap gains `CodeCommand.ShowActions`, `FormatDocument` and `FormatSelection`, which `code-keymap` already reads
from the table.

## Impact

- The code engine gains two sessions, two provider interfaces and the types they answer with, all in the contract.
- `CodeEditor` gains `ActionProviders` and `FormattingProviders`.
- The light bulb is a glyph of the editor's own, so no page without an editor carries it.
- The strings the list speaks are added in every language the SDK speaks.
- An editor given neither provider draws, asks and claims nothing new.
