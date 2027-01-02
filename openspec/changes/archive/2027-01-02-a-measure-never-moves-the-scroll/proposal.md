# Proposal

Closes #3420, a Bug under #3395.

## Why

On the web a scroll view near its end jumped up each time a `LayoutBuilder` in it was measured, which every build of its component
does. In a form 1,324 px tall, in a view of 644 that held a builder 332 px tall, pressing any control near the end took the offset
from 680 to 348.

The room of a builder is read with its box emptied, so that what it holds never feeds back into it. For those two reads what stands
after the box moves up, the view has less to scroll over than where the reader is, and the browser cuts the offset to that. Nothing
gives it back. A custom layout reads its room the same way and moved the page the same way.

It lost presses too. A field that is left builds its form, so a pointer that went down on a control after typing came up over another
element, and the click went to neither.

## What Changes

- **While a box is measured, every scroller around it is held where it stands**: an element out of the flow stands past the end of
  what the scroller scrolls over, and leaves with the measure. It holds for a view, a view in another one, one that scrolls sideways,
  in both reading directions, and the page's own scroll.
- **A `LayoutBuilder` and a custom layout measure under it**, as a pass is written and as a box is resized. A pass holds each scroller
  once for all the boxes it measures.
- **What holds a scroller is no change of the page to the focus manager**, which would otherwise read its stops again at every key
  typed in such a form.
- **The browser suite runs a spec in WebKit where it asks** (`// WebKit too:`), and this one asks.

An app changes nothing.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

- `scrolling`: a new requirement, "A box measured in a scroll view moves nothing".

## Impact

- **`src/eQuantic.UI.Runtime`**: `dom/held-places.ts` (new), `shared/layout-builders.ts`, `shared/custom-layouts.ts`,
  `dom/focusables.ts`.
- **`tests/e2e`**: `measured-in-place.spec.ts` (new), the WebKit project, and CI's `browser` job, which installs WebKit beside the other
  two.
- **Neither the contract's public surface nor the developer surface moves.** Photon is untouched: it lays a builder out inside its own
  layout and empties nothing.
