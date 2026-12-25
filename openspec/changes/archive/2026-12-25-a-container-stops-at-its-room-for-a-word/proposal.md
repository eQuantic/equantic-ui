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
  text of that width. An app writes nothing for it, and the markup is what it was.
- A row, and a grid with a column as wide as what it holds, keep a word whole when what they hold stands side by side, as they
  did: "Total" beside a long sentence is still "Total".
- What is meant to be wider than the room, a box of a fixed width, a canvas or what a horizontal `ScrollView` scrolls to, is as
  wide as it was.

## What it does not do

A row whose texts do not fit it, with no `Flexible` among them, still runs past its end, on the web as on Photon.

## Impact

- `src/eQuantic.UI.Web`: the theme's rule for a text, and the atomic rules of the few declarations that settle a width
- `src/eQuantic.UI.Runtime/src/shared`: their twin
- `openspec/specs/typography`
