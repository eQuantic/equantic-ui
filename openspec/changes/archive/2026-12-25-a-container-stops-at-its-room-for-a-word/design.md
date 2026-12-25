# Design

## Context

CSS asks a word how narrow it can be, its min-content width, and `fit-content` is never under the answer. `overflow-wrap:
break-word` breaks a word that does not fit and leaves the answer at the whole word. `anywhere` breaks it at the same places and
answers with a letter, so the container stops at its room. #2912 measured `anywhere` everywhere and refused it: a flex line
whose items are too wide takes from each one down to its min-content width, and a short word beside a long sentence was drawn a
letter to a line.

So a word has two right answers, by where it stands, and nothing in the text says which.

## Decisions

### A line says it is one, and what stands in it reads that

`--eq-line` is empty in a line and not there anywhere else, so `var(--eq-line) break-word` is the whole word in a line and no value
out of one, where a text falls back to `anywhere`. A custom property inherits, so a line says it once for all it holds, however
deep: the line asks for all of it. What says it is the declaration that settles the width, in the declaration's own atomic rule:

| declaration | what it says | why |
|---|---|---|
| `flex-direction: row`, a grid with an `auto` column | a line, to each item that has another beside it | the line takes from an item down to its min-content width |
| `position: absolute` or `fixed` | a line, to what is in it | what is left past its edge may be less than a word |
| `flex-wrap: wrap` | what the row itself was told, to each item | an item too wide has a line of its own, and nothing is taken |
| `min-width: 0` | what its line was told, to what is in it | the line does not ask it, and a line around that one does |
| `width: <n>px`, of the window, `overflow-x: auto` | no line, to what is in it | no word takes part in that width |

A share (`min-width: 0`) said "a room" in the first version, and that is not enough: a row beside a sentence, with "Total" in a
`Flexible` in it, is measured by the outer row, which asked the word and got a letter. So the share takes what its own line was
told, and only a width no word takes part in ends a line.

### In a line, a cap where a room is settled

Where a share stands in two lines its word answers with itself, and a container in it is as wide as that word again. `--eq-cap` is
`100%` from where a room is settled inside a line (a share, a cap in pixels, a grid's column) down to the next line, and
`max-width: var(--eq-line) var(--eq-cap)` on every element of ours stops at what holds it. It counts only in a line, because a
container of a box 500 wide is as wide as the box on Photon, past its room, and outside a line `anywhere` needs no cap. A stack's
one cell takes the same bound.

### What stands out of the flow

A `Positioned` has what is left of the stack past its edge, which is little for a badge on an icon or a label near the far edge, and
its short word was broken into letters. So it says a line, as a row does, and its word is whole and runs past, as it did. Where
the stack declares a width and the box has all of it, from both edges or from one at zero, the stack is its room: the anchor has
the class `eq-room`, which ends the line. A panel and an overlay end it too, whatever line opened them.

### Written after the declaration, in the rule the declaration has

Both atomizers write a class for each declaration already, and the class's rule is the one place every element with that
declaration has, so an element gains nothing. One element may hold several of these, and its classes come in no order, so each has
a weight of its own through `:where` and `:not`: what a line says of its items, what a wrapping row says of them, a share, a
width of its own.

## Rejected

- **A class on each container that shrinks to what it holds.** Every node of a page gains it, on both sides, and which one shrinks
  depends on where it stands, which a node being lowered does not know.
- **`max-width: 100%` on every container.** One around a box 500 wide then stops at its room, where Photon's is as wide as the
  box, and in a row what stands after it is drawn over it.
- **`max-width: 100%` with `overflow: hidden` on the container.** It cuts the word, where Photon breaks it, and the container's
  shadow and focus ring with it.
- **`min-width: 0` on every item of a line.** The line then squeezes the short word, which is #2912's own refusal.
- **`contain: inline-size` on the text.** Its container would take no width from it at all.

## Risks

A browser without nested rules drops the line's part, and a short word beside a long sentence would break there. The form written
here asks for Chrome 112, Safari 16.5 and Firefox 117, and `light-dark()`, which the theme's own rules use, for newer ones.

A page styled whole again takes 0.4 µs more for each element: 24,000 of them went from 19 ms to 29.
