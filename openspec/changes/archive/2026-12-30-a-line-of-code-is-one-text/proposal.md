## Why

Closes #3157, found by measuring the editor beside others (#3081).

A line of code was a row in a box in a row, with a text for each token and one more for a space between two words of the same
colour, and a gutter line was four boxes and a text. The editor's page held 1,453 nodes for 48 lines, about twice what two
other editors hold for the same document, and in the HTML a server writes each of those texts said its size, its face and
its whole style again.

## What Changes

- A line of code is one box with one text in it. The text is in the code's own ink, and a stretch of another colour is a run
  that says its colour alone. A space goes with what is beside it, so it starts no run.
- What stands on cells of its own is where it was: a wide letter's box, a run of wide letters, a folded header's marker and
  the room before the columns in view of a long line.
- A gutter line is one box, with the breakpoint's mark and the number straight inside it. A line that starts a region, or
  whose number can be pressed, keeps a box for the number beside the chevron.
- A line is as wide as its text whatever the code was taken for, so the page a server writes, where nothing is measured,
  still shows it whole.

An app writes nothing new, and the code looks as it did.
