# Design

## Prior art

- **Flutter**: `RenderParagraph` clips to its size only when the text overflowed, in lines or in width, and with
  `TextOverflow.ellipsis` paints a paragraph the engine already cut: no line after the last exists, so nothing has to be hidden
  and a tail is never lost. Photon is built that way here.
- **.NET MAUI**: `MaxLines` and `LineBreakMode` go to the platform's label, which lays out only the lines it keeps.
- **Blazor**: has no text of its own. An app writes the CSS.

CSS has no paragraph that ends. `-webkit-line-clamp` puts the ellipsis on the last line and lays the rest out below it, and both
engines measured paint those lines unless something clips them.

## One line

`overflow: clip visible` cuts at the width and nowhere else, and `text-overflow` asks only for the inline axis to be cut. The ink
is that of the same words with no limit, to the pixel, in Chromium and Firefox.

## Several lines

`overflow: clip` with `overflow-clip-margin`, which moves the cut out of the box. How far: the tails need less the taller the line
is, and the first ink of the line after the last stands further away the taller the line is. Over thirteen fonts, two weights and
seven line heights, at 60px, in both engines:

| line / size | the hidden line begins to show at | the tails need |
|---|---|---|
| 1 | 0.05em | 0.1em |
| 1.05 | 0.06em | 0.06em |
| 1.1 | 0.1em | 0.04em |
| 1.15 | 0.12em | 0.03em |
| 1.2 | over 0.12em | 0 |

A constant that shows nothing at 1 (0.04em) loses four pixels of a bold accent at 1.1. So the margin follows the line, half of it
less 0.475em, never under 0 nor over 0.15em: nothing of the next line showed in any cell, and the tails are whole from 1.06 up.

It is written worked out. Chromium 145 refuses `calc()`, `max()` and a variable that holds either in this property, and falls to 0
without a word. The role's rule carries it beside the line height it follows; on an element that is not cut it says nothing.

## What `hidden` implied

A scroll container's automatic minimum size is 0, so a row could squeeze a text, and `clip` makes none. The classes say
`min-width: 0` and `min-height: 0`. `hidden` stays written before `clip`, for a browser that has none.

## Ruled out

- A second column for the hidden lines: Chromium loses a line and Firefox the ellipsis.
- `clip-path` alone: the hidden lines count as what an ancestor scrolls.
- Padding with a negative margin: the margin collapses through a parent that is a block.
- Asking whether the text did overflow: no style can tell a text of exactly its lines from a longer one.
