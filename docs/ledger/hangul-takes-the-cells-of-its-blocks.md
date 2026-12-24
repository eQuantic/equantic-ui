- **2026-12-24 · Hangul takes the cells of its blocks**
  ([#860](https://github.com/eQuantic/equantic-ui/issues/860)): the code engine counted an element of Hangul by its first
  letter, so a vowel with no consonant took one cell and two consonants took two, while a font drew up to 1.82 and 3.64 and
  pushed the rest of the line off the grid. Each block, a syllable or a letter that joins none, takes two cells now, measured
  on macOS, Windows and Linux in Chromium and Firefox, and is drawn in a box that wide. Proposed and archived through
  OpenSpec (`openspec/specs/code-cells`).
