## What was measured

The dashboard's code font (`ui-monospace, SFMono-Regular, Menlo, Consolas, monospace`), a canvas and a span, in cells of the
face, in Chromium and in Firefox: this Mac, a Windows runner and an Ubuntu one, the last with the fonts it comes with, with
Noto CJK and with Nanum Gothic Coding ([the run](https://github.com/eQuantic/equantic-ui/actions/runs/51521979423)).

| | macOS | Windows | Linux |
|---|---|---|---|
| a consonant, a vowel or a final alone | 1.00 to 1.66 | 1.82 | 1.53 to 1.66 |
| a syllable, in one character or in letters | 1.44 | 1.82 | 1.53 to 1.66 |
| two consonants, or a vowel and a final | 2.87 | 3.64 | 3.06 to 3.32 |
| three consonants | 4.31 | 5.46 | 4.58 to 4.98 |

So a block is what has a width, whatever it is made of, and two cells hold it everywhere. One cell for a lone vowel, the other
answer #860 left open, holds it nowhere but in a few letters of one face.

Firefox on Linux draws a syllable with its final as two blocks when the face has no composed glyph for the letters. That is a
syllable, and the face's failing: the count stays Unicode's.

## Prior art

**Flutter** and **.NET MAUI** ask the text engine where each character stands and have no grid. **Blazor** has no code editor.

**VS Code** asks the browser too, for a line it knows is not plain, and its lines are not a grid either. **Terminals** are, and
count by letter: a vowel or a final takes no cell, which is right only after a consonant. `Bun.stringWidth`, the oracle
`CellWidthOracleTests` holds the table to, does the same, so it answers 0 for a vowel that stands alone and is drawn.

## Decisions

**Count blocks, by the rule Unicode composes with.** A consonant begins a block, a vowel joins a consonant that has none, a
final joins a vowel that joined or a syllable that has no final, and anything else begins a block. NFC writes each block of
modern Hangul as one character, so it is the oracle the tests hold every run of up to four letters to.

**The vowel filler (U+1160) is no block.** It is drawn as nothing in Firefox and on a Mac, Bun counts it as none, and it is
there to show the final after it alone. After a consonant it joins as a vowel does.

**`IsWide` stays the property.** East Asian Width says nothing of a lone vowel, and the element is what has a width.
