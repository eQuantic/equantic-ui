# Proposal

Closes #3115 and #3116, sub-issues of #2901.

## Why

A key in the code editor cost more the longer the file was, and at many carets it cost that once for each caret. Under
Chromium's profiler on a Mac, the main thread spent 12 ms on a key in 1,000 lines of Python, 26 ms in 100,000 lines and
115 ms at 100 carets in 20,000 lines. The benchmark beside Monaco and CodeMirror 6 (#3081) found it: in both of them a
key costs the same at any of those lengths.

Three things grew with the file. Every region that folds was carried through every edit, a copy of each, though a key
inside a line moves none. Every build handed the block every region of the file and asked of each whether it was
folded. Every edit copied the document's lines one at a time, once per caret. A fourth was paid by every page: the
text of a length that is not a whole number was worked out again with big integers at every render, which was a third
of a key in a line of 9,900 characters.

## What Changes

- An edit that moves no line carries no region: it only shows the line it is on when a fold hides it. One that does
  move lines shifts the regions under it by a number, and makes again only the ones it reaches.
- The editor hands its block the regions of the lines the build draws, and the folded ones, whose markers the code is
  made wide enough for.
- A replacement copies the lines whole and writes the ones its range reaches.
- The web's runtime keeps the text of a fractional number once it has worked it out, up to 4,096 of them for each count
  of decimals, and starts over past that, since an animation asks for values that never come back.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `code-folding`: what a key asks of the regions, whatever the length of the file.

## Impact

- **Public surface**: `CodeFolding.RegionsIn(first, last)` and `CodeFolding.FoldedRegions`, which a view that draws a
  part of a file reads. **Developer surface**: none.
- **Every page**: the numbers of its styles keep the text they had, to the last digit.
- **Tests**: `CodeFoldingOfALongFileTests` counts what a key makes and what a build is handed, never the clock, and
  holds the regions after 1,500 seeded edits to carrying each one through every edit in turn. `CodeModelTests` holds a
  replacement to the text with its range written again. `css-values.spec.ts` counts the texts a second render works out.
