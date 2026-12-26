## Why

Closes #2841, a Bug found while #1444 was measured with real screen readers. A person who picks a card of a sortable list
up with Space hears nothing, and hears the steps from the second one on. The words lost are the ones that say the item was
picked up and where it stands. The live region a keyboard's carry speaks through was made with its first words in it, and
a screen reader follows only a region it already knows. The same measurement showed a second thing: VoiceOver says nothing
that stands outside a modal dialog, so a list sorted inside a dialog said none of its steps.

## What Changes

- The region is in the page, empty, as soon as the focus is on an item a keyboard can carry, which always comes before the
  key that picks it up. An item that had the focus before the page's code ran has its region, and the description that
  names its keys, once the page is alive.
- A list or a zone that stands in a modal dialog is said through a region inside that dialog.
- The reconciler places its children before what someone else put after them in the same element. It counted them from the
  element's end, so a child it replaced in a dialog would have landed after the region.

`Sortable`, `DropZone` and what is built on them, a tree's moves and a table's columns, speak this way. Nothing an app
writes changes, and the public surface does not move.

## Capabilities

### Modified Capabilities

- `screen-reader-parity`: the steps of a keyboard's carry are heard from the first one, in a page and in a modal dialog.

## Impact

- `src/eQuantic.UI.Runtime`: `dom/carry.ts`, which `dom/sortable.ts` and `dom/drop-zone.ts` speak through, and
  `dom/reconciler.ts`.
- The served runtime: the reconciler is in its core.
- Photon marks the list itself live and is not touched.
