- **2026-12-14 · A floating header is fixed to the window on Photon**: a Bug under #2069
  ([#2161](https://github.com/eQuantic/equantic-ui/issues/2161)). The web lowers a floating `Pinned` as
  `position: fixed` at its offset, across the window, out of the flow. Photon laid it out in its column, a gap below
  it, and pinned it like a sticky header once the rows scrolled past. It is now laid out against the window and placed
  there once every ancestor is placed, a line gives it no room and no gap, and it is painted at the end of its layer,
  above the whole page, where no scroller it is written in clips it, keeping its place in the document for Tab. Measured in Chrome and on Photon with one tree: the header at 8 across
  the window, the rows at 0 and 70, scrolled or not. Proposed and archived through OpenSpec
  (`openspec/specs/scrolling`).
