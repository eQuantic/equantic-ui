- **2026-12-09 · A pinned header is above the rows under it on Photon**: a pinned header painted under the rows
  scrolled below it and lost its presses to them, because Photon painted a surface's children in child order and a
  header is the first. A node's children are now emitted in paint order, its pinned ones after the rest and its
  floating ones after those, as the web's sticky header sits at z-index 100 and floating chrome at 110; measured in a
  browser with the same tree, the header is on top. Its focus stops, shortcuts and live regions keep their place in
  the document, so Tab, a chord's precedence and the order a reader hears two changes in do not move
  ([#2160](https://github.com/eQuantic/equantic-ui/issues/2160), under
  [#2069](https://github.com/eQuantic/equantic-ui/issues/2069)).
