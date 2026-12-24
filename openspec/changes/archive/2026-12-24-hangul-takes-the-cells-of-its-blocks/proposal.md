## Why

Closes #860, found by the review of #854.

The code engine gave a text element of Hangul the cells of its first character. That is right for a syllable written in
conjoining letters (consonant, vowel, final), which a font draws as one block. Unicode makes one element of any run of those
letters, though, and a font joins only a syllable's. A vowel with no consonant was counted as one cell and drawn up to 1.82
wide, and two consonants were counted as two and drawn up to 3.64. The rest of the line was drawn to the right of where the
caret and the selection stood.

## What Changes

- An element of Hangul takes two cells for each block it is drawn as: a syllable, or a letter that joins none.
- `CodeBlock` draws any element of more than one cell in a box as wide as its cells, where it did so for two cells only.

No public member changes. Of docs/PRINCIPLES.md it follows the rule that an answer is measured on the real engine before it is
chosen: the widths below come from three systems and two browsers.
