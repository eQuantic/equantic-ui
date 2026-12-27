# A grid's item fills its cell

## Why

Closes #2829, a bug under #2736. A `Grid`'s item that states no size was as large as its content on Photon and as large as its
cell in a browser, so the same screen came out in two shapes. Measured on the Studio's gallery, a card in a column 233 wide
was 57.9 wide, the width of its longest text, and the picture in it, which fills the card, was not drawn at all.

The same grid differs on what it does with the room it has left. Measured in Chromium: a grid 210 tall with a gap of 10 and
two rows draws rows of 100 each, and on Photon each was as tall as its content with the rest empty under them. A grid 320 wide
of `[Auto, Fixed(50), Auto]` draws its automatic columns 125 wide, and on Photon each was as wide as its content.

## Prior art

- **CSS**, which the web realizer writes the grid in, stretches an item to its area on both axes by default
  (`justify-items` and `align-items` are `normal`), and stretches the tracks it sizes from their content over the room a grid of
  a definite size has left (`justify-content` and `align-content` are `normal`).
- **Flutter**'s `GridView` gives every tile a tight size, its tile's. Its `Table` sizes rows from their content and stretches a
  cell with `TableCellVerticalAlignment.fill`.
- **MAUI**'s `Grid` gives a view its cell on both axes, `Fill` being the default of `HorizontalOptions` and `VerticalOptions`.

## What Changes

- On Photon an item that states no size is as wide as the columns it spans and as tall as its row. The stretch reaches through
  a `Pressable` and a `Link`, as a `Row`'s and a `Column`'s does. An item with a size keeps it, a cap and an aspect included.
- On Photon a grid with a height of its own shares what its rows leave of it equally among them, and one with a width of its
  own and no flexible column shares what its columns leave among the automatic ones.
- The web does all of it already. A control in a row taller than it gives what it holds the width alone there, which is #2714.

## Impact

- Spec: `layout`, two requirements added.
- Code: `MeasureGrid` on Photon, and `MeasureNavigable`, whose rows keep their heights in a group taller than they are. Neither
  the public surface nor the developer surface moves.
- An app's Photon screens change shape where a grid holds an item with no size, states a height, or has automatic columns and
  room to spare. They become what the browser draws. The wiki's Upgrading page says what to write to keep the old shape.
- A grid whose items are as tall as their rows is measured once, as it was. An item shorter than its row is measured a second
  time, at the row's height, unless it is a text.
