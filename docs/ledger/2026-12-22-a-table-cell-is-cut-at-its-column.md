- **2026-12-22 · A table's cell is cut at its column's edge, and a menu opened in one is not**: a Bug under #2498
  ([#2681](https://github.com/eQuantic/equantic-ui/issues/2681)). A flexible column holds its share of a `DataTable`
  whatever its cells ask for, down to nothing, and a cell drew all of its content all the same: in a payments row 624
  wide the customers' names covered 86 of the methods beside them in a browser and 20 on Photon, and in a window of
  390 the names, or on Photon the customers' pictures, stood over the methods whole. Each cell now cuts what does not
  fit it, a heading included, with its inset inside the cut, since a box as wide as its own inset would still show 24
  of a column of no width. On Photon a panel is a layer no box cuts. On the web a menu, a list or a tooltip opened in
  a cell was a box inside it, so the runtime takes a panel out of any box with `Clip` that would cut it, keeps it at
  its anchor whatever moves that and inside the window, and puts it back when it closes. A transform or a
  blur, on that box or between it and the panel, still holds the panel in (#2806). A browser also scrolls such a
  box to show a control the keyboard reaches past its edge, or to follow a selection, so the runtime puts it back at its
  start when the focus leaves it, or at once when it does not hold it. Measured at
  the five widths of the issue, as the server wrote the page and hydrated, and on Photon. The least width of a
  flexible column goes with #2722. Proposed and archived through OpenSpec (`openspec/specs/data-table`,
  `openspec/specs/anchored-panels`).
