- **2026-12-23 · On Photon a vertical wheel over wide code scrolls it down**: the host asked the topmost scroll view
  first and a horizontal one took a vertical movement, so code wider than its view, and a page with a strip under the
  pointer, went sideways to the end before they moved down. The strip takes that wheel only where nothing around it or
  inside it scrolls vertically ([#2761](https://github.com/eQuantic/equantic-ui/issues/2761)). Found in its review: the
  host's walk from a control to what is around it took a `LayoutBuilder` and an `AnimatedBuilder` for a layer over the
  page, so inside one a focus-scoped `Shortcut` did not answer, Tab scrolled nothing into view and a sortable list
  did not own its items. Proposed and archived through OpenSpec (`openspec/specs/scrolling`, `openspec/specs/layout`).
