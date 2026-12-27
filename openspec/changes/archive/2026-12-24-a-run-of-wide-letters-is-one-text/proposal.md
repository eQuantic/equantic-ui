## Why

Closes #2932, found while the performance of the Android reader's events was measured (#2928).

`CodeBlock` drew every element of more than one cell in a box as wide as its cells, so that a font's advance cannot move the
rest of the line off the grid the caret stands on. That is three nodes a character. A file in Chinese or Japanese cost them for
every character of the lines in view, on every frame: with 300 characters a line, an 800 by 700 view took 67 ms a frame where
Latin letters take 1 ms, and a server wrote a box and a text for each of them into the page.

The same box hid the text in that page. A server measures nothing, so a column is 0 wide there, and each character stood in a
box 0 wide that cuts what is outside it. Wide characters showed only once the page had hydrated and measured.

## What Changes

- Letters of two cells that follow each other are drawn as one text, with the space between them that puts each on its cells,
  in a box as wide as all of them. Up to 32 go in one text.
- Where the text does not measure what its cells take, each element keeps a box of its own, as today.
- With no column measured, a wide element goes in the run it stands in, and the page a server writes shows it.

No public member changes, and an app writes nothing new. On Photon the shells space letters since #2584, so a
run is one text there too. A target whose measure says that it spaces none draws the boxes it drew.
