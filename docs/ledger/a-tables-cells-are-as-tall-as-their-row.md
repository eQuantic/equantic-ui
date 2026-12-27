- **2026-12-27 · What a table's row draws stands in its middle**: a `DataTable`'s row states a least height, of the box
  around the grid of its cells, and the grid was as tall as the tallest of them, so it stood at the row's top and a
  checkbox had 10 over it and 20 under. Each cell takes the row's least height now, less the border the row draws, as
  Flutter's table does, a row still loading and the selection column's cells too, on the web and on Photon
  ([#2824](https://github.com/eQuantic/equantic-ui/issues/2824)). A cell cuts what it draws, a control's touch target
  with it, and one in a row of the default height keeps its whole 48. Proposed and archived through OpenSpec
  (`openspec/specs/data-table`).
