## Why

Closes #2309, a Bug. A component whose own state changes is lowered again alone, and what its ancestors had done to its
root is done again as a difference: what the root carries now, less what the component itself had written. Some of what an
ancestor writes is not a difference but a rule that reads the child, and its answer for the old root is not its answer for
the new one. Six places write so:

- A `Directionality` writes `dir` only where its child says no direction. A component whose own inner direction went kept
  none, and a right-to-left section's text flipped to the page's direction. One that gained its own had it written over.
- A `SortableItem` and a `DragItem` make their child a Tab stop only where it takes no focus itself. An item that stopped
  being a button could no longer be picked up from the keyboard.
- A `Sortable` and a `DropZone` with a label make their child a labelled group only where it says no role.
- Those items, a `Draggable` and a `DragDismiss` replace what their child says of the pointer. An item that went from a
  button to a row carried both answers, and the order of the style rules decided whether a pointer could pick it up.

It also closes #2821, found on the way. A layer that plays its exit is laid under the document's body, where nothing its
section says reaches it: a dialog inside a right-to-left section flipped to left to right as it closed, and one inside a
section with a theme of its own closed in the page's font, ink and gaps. The copy of a carried item takes most of that with
it, and not the sign that turned glyphs follow.

## What Changes

- An ancestor that writes by reading its child's root says so with its rule, and the rule is kept with the component's
  record. A component lowered alone has its new root asked by the same rules, so it still lowers alone.
- The rules and the differences are done again in the order the ancestors did them: the record keeps the root as it stood
  before and after each rule, so what a rule wrote is never taken for a difference, and a class appended after one, a
  bookmark's, comes back where it stood.
- A layer that plays its exit and the copy of a carried item take what their section says through one function, the
  direction as the `dir` attribute the token sheet's sign follows, and as the style the browser computed, which is another
  answer where markup an app wrote by hand says `dir="auto"`.

The section lowers no more of the page than it did. Marking the child as read, as a `Theme` does for its faces, would have
been the shorter fix, and every press inside a section would have lowered the whole page.

Nothing an app writes changes, and no public surface moves. Photon draws a whole frame and has no such case, and the
server draws once.

## Capabilities

### Modified Capabilities

- `element-tree`: "A dirty element in the browser lowers its own subtree" says what is done again where a parent wrote by
  what the child says itself, and a new requirement says what an element drawn outside its section keeps.

## Impact

- `src/eQuantic.UI.Runtime`: `lowered-records.ts` (`writeByRule`, `replay`), `replaceAtomicDeclaration`, and the lowerings
  of a direction, a sortable list and its items, a drop zone and its items. The served runtime's size record.
- `src/dom/section-values.ts`, read by `carry.ts` and `reconciler.ts`.
- `ancestor-rules.spec.ts` holds each place, changed both ways, and `subtree-theme-faces.spec.ts` drops the case recorded
  as failing. `section-values.spec.ts` holds the two elements that leave.
