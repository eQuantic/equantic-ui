## Why

Closes #1126, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). In the middle of a
method of two hundred lines nothing on screen says which method it is, or which class, and a person scrolls up to read
it and back down again. An IDE keeps those lines at the top of the view. The editor did not.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- `CodeEditor` keeps the lines that open the scopes the top of the view is inside, the class and the method in it, over the
  code as it scrolls: five at most and a quarter of the view, and with more scopes than that, the outer ones.
- Each has its number, its colours and its mark in the gutter, and slides sideways with the code. The end of its scope
  pushes it away.
- A press on one goes to its line, as a jump the person can come back from, and leaves the keyboard with the code.
- It reads what the editor's `SymbolProviders` answer, the ones Go to symbol asks. With no provider nothing is pinned.
- It is on by default, and `PinScopes = false` turns it off.
- Nothing the editor brings into view stands behind the pinned lines: not the caret as it goes up, not a match or a
  symbol, not a card or the light bulb.
- An app that draws an editor of its own reads the same lines from `CodeEditorController.PinnedScopes`, and gives its
  `CodeSurface` a `ScrollPadding`, the room kept around the caret when it is brought into view.

## Capabilities

### New Capabilities

- `code-pinned-scopes`: which scopes are pinned over the code, where each line stands, what a press on one does, and what
  stays clear of them.

### Modified Capabilities

None.

## Impact

- An editor that has `SymbolProviders` looks different after the upgrade: it has lines over its code as it scrolls.
- Its providers are asked when a document opens and after each pause in the typing, where before only Go to symbol asked
  them.
- The factory `CodeSurface(…)` gains an optional parameter, so its signature changes.
