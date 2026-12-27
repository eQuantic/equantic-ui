- **2026-12-24 · A line in Chinese is drawn as text again, and shows before the page hydrates**
  ([#2932](https://github.com/eQuantic/equantic-ui/issues/2932)): `CodeBlock` stood every character of two cells in a box of
  its own to keep it on the grid, three nodes a character on every frame, and a page of them scrolled at 67 ms a frame where
  Latin letters take one. A server measures no text, so there the boxes were 0 wide and the characters did not show at all.
  Letters that follow each other are one text now, spaced so that each stands on its cells, and the text is measured before
  it is trusted: letters of two fonts, as kanji and kana on a Mac, go as a text for each stretch of a font, and a target that
  spaces none gets the boxes back. The idea of spacing a run by what its font leaves short is xterm.js's. Proposed and
  archived through OpenSpec (`openspec/specs/code-cells`).
