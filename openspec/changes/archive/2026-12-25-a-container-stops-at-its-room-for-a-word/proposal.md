# Proposal

Closes #2930, a Bug.

## Why

A word wider than its text breaks inside it since #2912. A container that takes the width of what it holds, a padded box, a
`Pressable`, a `Stack` or a `Column` in a column that starts its children, was still as wide on the web as the longest word in
it. The text was as wide as the word then, so there was nothing to break, and a badge, a card or a button with a German
compound ran past the page. On Photon the same container stops at the room it stands in, and the word breaks inside it.

## Prior art

- **Flutter** hands constraints down: a child is told the width it may have, and `RenderParagraph` breaks a word that does not
  fit it. A container that wraps its child is never wider than its own constraint, and a `Row` gives what has no `Flexible`
  an unbounded width, where nothing breaks.
- **Blazor** leaves it to CSS: a `fit-content` box is as wide as its longest word, and Bootstrap's `text-break` breaks it when
  the app remembers.
- **.NET MAUI** measures a layout's children with the width the layout has, so a label in a `HorizontalStackLayout` keeps its
  line and one in a `Grid` or a `VerticalStackLayout` wraps in its room.

Photon follows Flutter already, and the web follows here.

## What Changes

- **On the web a container as wide as what it holds is no wider than its room for a word**, and the word breaks in it as in a
  text of that width. An app writes nothing for it.
- A row, and a grid with a column as wide as what it holds, keep a word whole when what they hold stands side by side, as they
  did: "Total" beside a long sentence is still "Total", in a row inside that row too. So is a label on an icon, or near the far
  edge of a stack.
- So are the parts of a row that shares itself out and is as wide as what it holds: a "Settings" beside an "OK" with the page free.
- What is meant to be wider than the room, a box of a fixed width, a canvas or what a horizontal `ScrollView` scrolls to, is as
  wide as it was, and stands where it stood. So is what an app draws in markup of its own.

## What it does not do

- A row whose texts do not fit it, with no `Flexible` among them, still runs past its end, on the web as on Photon, and so
  does a box around a long word that is an item of a row and no share of it.
- A `Positioned` with an offset of its own is as wide as its longest word, as it was, where Photon breaks the word at what the stack
  has left.
- A box with no more than a `MaxWidth`, inside a row and no share of it, keeps a word whole, as it did.

## Impact

- `src/eQuantic.UI.Web`: the theme's rules for a text and for each declaration that settles a width, the atomic rules of the
  three with a size in them, and a class on a `Positioned` that has the whole of its stack and on a floating header
- `src/eQuantic.UI.Runtime/src/shared`: their twin
- `openspec/specs/typography`
