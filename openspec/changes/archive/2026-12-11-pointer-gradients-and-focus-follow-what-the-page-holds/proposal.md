# Proposal

Closes #2217, #2218 and #2219, Bugs under #2069 found by the secondary review of #2205 and fixed in it. Each was on main
before the lowering moved.

## Why

- **#2217.** A code surface kept what pressed it in one render's closure. A finger's press renders again, so the
  compatibility `mousedown` that follows the touch met a new handler that believed a mouse pressed, and the model heard a
  second press after the release. A release on a note, the completion list or a pressable inside the surface reached the
  surface's `pointerup`, which handed the model an `up` and set the pointer at rest from the code under it.
- **#2218.** The registry of a document's vector gradients kept the ids it had learned from a container that went away
  when it adopted another that already had a `<defs>`. A gradient only the old one declared was believed declared, and a
  fill naming it painted nothing.
- **#2219.** An entry that selects on focus remembered a press until the next `focus`. A press in an entry that already
  held the focus set it with no `focus` after, so when Tab brought the focus back the entry kept its caret instead of
  selecting all.

## What Changes

- The code surface keeps what pressed it on its position's state, written by every `pointerdown`. The note and the list
  stop `pointerup`, and the surface's `pointerup` returns over a pressable after it releases any capture it took.
- Adopting a found `#eq-vectors` leaves the registry holding exactly that container's ids.
- An entry that selects on focus hears the focus leave, which forgets the press.

None changes the DOM the lowering writes.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `code-editor`: a finger's press reaches the model once, and a release over what is drawn on the code is not the code's.
- `vector-shapes`: a gradient is declared in the container the document holds.
- `text-entry`: a press made while the entry held the focus is forgotten when the focus leaves.

## Impact

- `src/eQuantic.UI.Runtime/src/shared/lowering/code-surface.ts`, `graphics.ts` and `text.ts`
- `src/eQuantic.UI.Runtime/src/shared/code-editor.spec.ts`, `vector-defs.spec.ts` and `text-input.spec.ts`
