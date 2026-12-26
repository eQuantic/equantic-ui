# A vertical wheel goes to what scrolls vertically

## Why

On Photon a vertical wheel over code wider than its view scrolled it sideways, and moved it down only once the sideways scroll
had reached its end (#2761). Eight notches of 100 over 200 lines of 200 columns, in a window of 700 by 400, left it 743 to the
side and at its first line. The host asks the topmost scroll view first, the code's sideways view stands inside its vertical
one, and a horizontal view took a vertical movement whenever there was no horizontal one. A page with a strip under the
pointer did the same.

## Prior art

- **Flutter**: a `Scrollable` takes a wheel only along its own axis (`_pointerSignalEventDelta`), and turns the axes when Shift
  is held with a mouse. The nearest one that can still move takes it.
- **A browser** gives a vertical wheel to the nearest view that scrolls vertically. At its end the wheel goes on to the next
  one around it, never sideways.
- **.NET MAUI** leaves it to the platform's own scroll view. **Blazor** is the browser.

Photon keeps one thing none of them does: a strip with nothing vertical around it still moves with a wheel of one axis, since a
plain mouse has no other way to move it. That is what the rule was written for, and it stays.

## What Changes

- A horizontal view takes a movement that is only vertical when nothing under the pointer that scrolls vertically, a view or a
  table, stands around it or inside it.
- Such a view keeps the wheel at its end too. It does not turn sideways there: the end of a file is where a wheel stops.
- One whose content fits has nowhere to go, so the strip moves.
- What stands in another layer has no say in it: a strip in a dialog moves sideways, whatever the page behind it can do. What
  the wheel does to that page itself is as it was.
- A horizontal movement no longer leaves its vertical part to a second horizontal view.
- Shift still asks for sideways, over a table whose columns ran out as well.
- What a `LayoutBuilder` or an `AnimatedBuilder` answers is inside what holds the builder. The host's walk from a control to
  what is around it stopped at both, taking them for a layer over the page, since all of them are built late. So a page
  written through a builder kept the defect, a focus-scoped `Shortcut` did not answer for a control in one, and Tab scrolled
  nothing into view there. A `Sortable` whose items came from one did not own them, and neither did a `DropZone`, and the menu key
  opened no menu declared around one.

## Impact

`PhotonHost.ScrollBy` and `PhotonHost.IsUnder`. No public name moves, and the web is as it was.
