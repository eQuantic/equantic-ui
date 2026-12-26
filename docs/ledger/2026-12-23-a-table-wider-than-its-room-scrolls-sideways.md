- **2026-12-23 · A table wider than its room scrolls sideways, headings and rows together**: a User Story of the
  1.0.0 milestone ([#2722](https://github.com/eQuantic/equantic-ui/issues/2722)). In a window of 390 the dashboard's
  payments table had 314 for 544 of columns, and what stood past its edge could not be reached on either target. The
  headings and the rows now stand in one view that scrolls sideways, as wide as the room and never narrower than the
  columns of known width, the selection column, the border and the least width of each flexible column, so a heading
  cannot leave its column, and a table that fits scrolls nothing and is drawn as before. A flexible column's least
  width is its `DataColumn.MinWidth`, 64 unless the app says another, and the grid gained it as
  `GridTrack.Flex(weight, min)`: CSS's `minmax(min, 1fr)` on the web, and on Photon the same sharing, where a column
  under its minimum takes it and the others share the rest again. Flutter's `DataTable` overflows until the app wraps
  it, and its `PaginatedDataTable` wraps itself as this one does. On Photon the view first measured such a table
  twice, and a frame of 200 rows that fit went from 8 ms to 16 on a Mac. Content that fills a sideways view and
  states its least width is measured once now, and the frame is what it was. What is left of it, every text measured
  again in every frame, is [#2860](https://github.com/eQuantic/equantic-ui/issues/2860). Proposed and archived
  through OpenSpec (`openspec/specs/data-table`, `openspec/specs/layout`, `openspec/specs/scrolling`).
