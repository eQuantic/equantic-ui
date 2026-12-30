- **2026-12-27 · A table's cell stands in the middle of its row**: a cell of a `Table` shorter than the tallest one of its row drew
  at the row's top: a line of text beside a picture 80 tall had 8 over it and 68 under it
  ([#3172](https://github.com/eQuantic/equantic-ui/issues/3172)). `Grid` takes a `Cross`, as a `Row` does, and a table's rows ask
  for the middle. On the web it is the grid's own `align-items`, and on Photon the pass that places the items offsets each one by
  the room its row leaves, so no cell got a node and none is measured twice. A cell whose content
  fills it is still as tall as its row on the web, and a grid taller than its rows shares the rest among them on Photon, as a
  browser does. A text cut to several lines or filled with a gradient is the grid's item too, since nothing stretches it down its
  row any more. Proposed and archived through OpenSpec
