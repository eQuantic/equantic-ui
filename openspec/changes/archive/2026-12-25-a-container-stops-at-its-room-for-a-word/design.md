# Design

## Context

CSS asks a word how narrow it can be, its min-content width, and `fit-content` is never under the answer. `overflow-wrap:
break-word` breaks a word that does not fit and leaves the answer at the whole word. `anywhere` breaks it at the same places and
answers with a letter, so the container stops at its room. #2912 measured `anywhere` everywhere and refused it: a flex line
whose items are too wide takes from each one down to its min-content width, and a short word beside a long sentence was drawn a
letter to a line.

So a word has two right answers, by where it stands, and nothing in the text says which.

## Decisions

### The word asks a custom property, and the container that knows answers

`overflow-wrap: var(--eq-wrap, anywhere)` on every text. A custom property inherits, so a container says it once for all that is in
it, however deep. What says it is the declaration that settles the width, in the declaration's own atomic rule:

| declaration | what it says | why |
|---|---|---|
| `flex-direction: row`, a grid with an `auto` column | `break-word`, to each item that has another beside it | the line takes from an item down to its min-content width |
| `flex-wrap: wrap` | `anywhere`, to each item | an item too wide has a line of its own, and nothing is taken |
| `min-width: 0`, `width: <n>px` | `anywhere`, to what is in it | its width is not its words' to decide |

An item's own word on it, a rule of one class, wins over its line's, which is written with `:where` and weighs nothing. So a
`Flexible` in a row, which has `min-width: 0`, is a room of its own again.

### It is written after the declaration, in the rule the declaration has

Both atomizers write a class for each declaration already, and the class's rule is the one place every element with that
declaration has. So no element gains a class, an attribute or a wrapper, the server's markup and the browser's are what they
were, and the cost is some bytes in the few rules that say it, once in a page.

## Rejected

- **A class on each container that shrinks to what it holds.** Every node of a page gains it, on both sides, and which one shrinks
  depends on where it stands, which a node being lowered does not know.
- **`max-width: 100%` with `overflow: hidden` on the container.** It cuts the word, where Photon breaks it, and the container's
  shadow and focus ring with it.
- **`min-width: 0` on every item of a line.** The line then squeezes the short word, which is #2912's own refusal.
- **`contain: inline-size` on the text.** Its container would take no width from it at all.

## Risks

A browser without nested rules drops the line's part, and a short word beside a long sentence would break there. The form written
here asks for Chrome 112, Safari 16.5 and Firefox 117, and `light-dark()`, which the theme's own rules use, for newer ones.
