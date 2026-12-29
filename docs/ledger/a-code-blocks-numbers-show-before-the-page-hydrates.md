- **2026-12-27 · A code block's numbers show before the page hydrates, and beside a marker**: two Bugs under #3142
  ([#3159](https://github.com/eQuantic/equantic-ui/issues/3159), [#3160](https://github.com/eQuantic/equantic-ui/issues/3160)).
  A server measures no text, so the gutter it wrote was as wide as its margins, no number showed, a comparison's changed lines
  had no wash, and the code moved as the page hydrated. The gutter there is as wide as its longest number laid out. It also
  spares the room of a marker, where it spared a digit, so line 125 of a marked file no longer reads `1…`.
