# Design

## Context

CSS asks a word how narrow it can be, its min-content width, and `fit-content` is never under the answer. `overflow-wrap:
break-word` breaks a word that does not fit and leaves the answer at the whole word. `anywhere` breaks it at the same places and
answers with a letter, so the container stops at its room. #2912 measured `anywhere` everywhere and refused it: a flex line
whose items are too wide takes from each one down to its min-content width, and a short word beside a long sentence was drawn a
letter to a line.

So a word has two right answers, by where it stands, and nothing in the text says which.

## Decisions

### What is inherited: a line, a width that comes from what an element holds, and a width in pixels

`--eq-line` is empty where a word may be asked how narrow it can be, and not there anywhere else, so `var(--eq-line) break-word` is
the whole word in a line and no value out of one, where a text falls back to `anywhere`. `--eq-hugs` is empty where an element is as
wide as what it holds. Both are custom properties, which inherit, so what settles a width says it once for all it holds, however
deep.

One of them was not enough. A share of a line is given its width by the line, so what stands in it has a room, unless the line
itself is as wide as what it holds. Two parts of a row that shares itself out, "OK" and "Settings" in a column that starts its
children, are as wide as the row's words make them, and "Settings" broke in a part of 57 with the page empty beside it. So a share
reads `--eq-hugs`, its line's own answer, and is a room only where the width came from the window or from a width in pixels all the
way down.

| what settles a width | what it says |
|---|---|
| a row, to its items | each hugs, and each with another beside it stands in a line |
| `flex-wrap: wrap`, to its items | the line the row itself stands in: an item too wide has a line of its own |
| the shares of a row, `min-width: 0`, and what fills with a least width of its own (`eq-fill-least`) | they hug where the row does, and stand in a line where it does |
| a grid with an `auto` column, to its items | they hug, in a line |
| `align-items`, and `align-self` over it | the items hug, or are as their column is where it stretches them |
| a stack, to the layers in its one cell | they hug |
| `width: 100%` | as what holds it |
| `width: fit-content`, what a view scrolls to | it hugs |
| `position: absolute` or `fixed` | it hugs, in a line: what is left past its edge may be less than a word |
| a width of the window | its own, and in a line the line takes from it down to its words |
| `width: <n>px` | its own, and what is in it stands in no line, but a mark in a corner |

### Out of the flow

A `Positioned` has what is left of the stack past its edge, which is little for a badge on an icon or a label near the far edge, so
its word is whole and runs past, as it did. One with both edges has the whole of its stack and is what the stack is (`eq-room`, and a
floating header is the same in the window). One with its only edge at zero has it to grow into, so it is a room of what the stack is
and what stands in it hugs (`eq-corner`). An overlay and a panel say it afresh, whatever line opened them.

A stack with a width in pixels may be as narrow as the icon it is drawn around, and a mark in its corner, "99+" on a bell of 24, is
wider than it by design. So a width in pixels says a third thing to all it holds, `--eq-px`, and a corner under one stands in a line:
its word runs past, as past any other edge.

### A layer that says how tall it is

A stack puts each layer in a cell, which is a flex line, and a fixed size does not shrink in one. That is right of a width. A layer
that says its height alone has no width to keep, and one centred in the stack ran out of it on both sides, so the start of its word was
off the page. Such a layer shrinks to the cell, as Photon hands it the stack's width.

### What leaves the page's root takes what it stood in

The copy of a carried item, and a layer that plays its exit, are laid under the body, where nothing says what the item stood in. Both
already took the faces and the spacing of their section with them, and take these three too.

### An app's own markup keeps what it had

An element of `HtmlElement` may be a line, a table or a column of any width, and its style is the app's to write. An element with
no class of ours is a line that hugs, so a text in it is drawn as its words ask, as before. What the SDK writes around a child
with nothing to say of how it is drawn, for a `Focus`, a `FocusScope`, a `Measured` and a `Navigable`, had no class either, so it
has one that says whose it is (`eq-stand-in`), and a test asks every wrapper of the vocabulary for one.

### Written once, by the class the declaration has

Both atomizers give a declaration a class, always the same for the same text, so what a declaration of one text says is written
once, in the theme's sheet, and finds the elements by that class: an element gains nothing, and the browser's twin has nothing to
repeat. A width in pixels, a part of the window and a grid's columns have a size in them, so those three say it in their own atomic
rule, on both sides. One element may meet several of these and its classes come in no order, so each has a weight of its own
through `:where` and `:not`, in the order of the table's precedence: the items' alignment, an item's own, a width of all of it, the
line's items, a share, a width in pixels.

## Rejected

- **A class on each container that shrinks to what it holds.** Every node of a page gains it, on both sides, and which one shrinks
  depends on where it stands, which a node being lowered does not know.
- **`max-width: 100%` on every container.** One around a box 500 wide then stops at its room, where Photon's is as wide as the
  box, and in a row what stands after it is drawn over it.
- **`max-width: 100%` with `overflow: hidden` on the container.** It cuts the word, where Photon breaks it, and the container's
  shadow and focus ring with it.
- **`min-width: 0` on every item of a line.** The line then squeezes the short word, which is #2912's own refusal.
- **`contain: inline-size` on the text.** Its container would take no width from it at all.
- **A cap, `max-width: 100%`, on what stands in a room inside a line.** The second version had it. A picture wider than its part of
  a line moved in it, a stack of a fixed width was cut to its column, and the cap knew nothing of where the row's own width came
  from.
- **Each declaration's part in its own atomic rule**, on both sides. It is 300 bytes less in a page and 300 more in the runtime,
  with the whole table written twice.

## What stays as it was

- A box that says no more than how wide it may be (`MaxWidth`), or a width of the window, inside a line: the line takes from it, so
  a word in it is whole.
- In equal parts that are texts or boxes, which a row makes as wide as their mean, the longer word breaks as it did. A `Stack` in
  each keeps it whole.
- A long word runs out of a share when another node stands between it and the row, an `InView`, an `AnimatedBuilder` or an arm of an
  `AdaptiveNode`: the row then holds no share, and asks what stands in it how narrow it can be.
- On Photon a badge on a stack that says its width breaks at what is left of it. On the web it runs past, a long word in the corner of
  a card of a width in pixels with it.
- Inside a view that scrolls both ways a word breaks at the view's width, as on Photon, where it scrolled sideways on the web.

## What a word did not do, and Photon does

Measured on Photon, each of these is drawn there as it is here now. On the web a text alone did it already, and what stood in a
container ran past instead, over what stood beside it.

- A share with no width left breaks a short word a letter to a line: a sentence that is no share takes the whole row, and leaves it
  nothing.
- A mark that the alignment of its stack puts in its corner has the width of the stack and no more, so "99+" on an icon of 24 takes
  two lines. One in a `Positioned` runs past.
- A stack in a grid's track of a width in pixels says no width of its own, so a mark in its corner breaks at the track.
- A box that closes by its width, a drawer that clips what it holds, breaks its words as it narrows, and is taller meanwhile. What
  must keep its height says it, or says the width of what it holds.

## Risks

The parts in the atomic rules are nested rules: Chrome 112, Safari 16.5 and Firefox 117. `light-dark()`, which the theme's own rules
use, asks for newer ones.

A page styled whole again takes 0.25 µs more for each element: 24,000 of them went from 13 ms to 19.
