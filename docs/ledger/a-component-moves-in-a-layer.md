- **2026-12-31 · A component that moves in an open layer is drawn where it stands now**: a page may keep a
  component in a field, and when that one moved in an open panel, a word that appeared above it being enough,
  the page lost it for one render. In a panel with no role, an overlay, a layout builder and an animated
  builder it kept its place and said what it had said before, and one that went from a panel to the page, or
  to another panel, did one or the other. The web looks a component up by its instance in an index of the
  positions, and the index took in the layers before the frame had shown them, so the position the component
  had left was found first. `ElementFrame`, on the server and in the browser, now leaves a layer out until
  the frame shows it. The server's markup lost the component too, on a page drawn in more than one frame, as
  one that loads its data is. Photon walks the positions and was right
  ([#3391](https://github.com/eQuantic/equantic-ui/issues/3391)). Proposed and archived through OpenSpec
  (`openspec/specs/element-tree`).
