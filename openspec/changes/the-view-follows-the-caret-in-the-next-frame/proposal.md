## Why

Closes #3146, found by the first runs of the code editors' benchmark (#3081).

In a browser, a key that took the caret out of view left the code where it was for two or three frames. The caret was written
at its new place at once, and the view scrolled to it on the frame after next: a jump to the last line showed the old lines,
with no caret, some 33 ms on an M4. The wait dates from before the runtime had a moment after a pass is written
(`after-write.ts`), where the focus of a dialog and the anchored panels are settled.

It also looked again 48 ms later, for a tab that delivers no frames, and pulled a reader who had scrolled in between back to
the caret.

## What Changes

- A code surface brings the caret into view once the pass that moved it is written, after the scrolls that pass asked for, and
  once.

An app writes nothing new.
