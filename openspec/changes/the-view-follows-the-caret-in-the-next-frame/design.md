# Design

## Prior art

- **Flutter**'s `EditableText` brings the caret into view in a callback after the frame that laid it out
  (`_scheduleShowCaretOnScreen`), so the scroll shows on the frame after that one.
- **Photon**, here, brings it into view as the frame that drew it ends, and draws again before it shows one.

## Decisions

- **After the write, not after a frame.** What the reveal needs is the caret's element at its new place, and the pass that
  lowered the new version wrote it. A frame later adds nothing, since the caret's place comes from the grid and not from a
  measure.
- **After the scrolls the same pass asked for.** A page that centres a line and moves the caret to it asks for both. The
  scroll views apply theirs in the microtask after the write, and the reveal runs in the one after, so it finds the caret in
  view and moves nothing.
- **Once.** The second look existed for a tab with no frames, and a microtask runs in any tab.
- The scroll event comes at the start of the next frame, before it is painted, and the lines are built there: that frame is
  the first a person sees.
