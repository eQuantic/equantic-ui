- **2026-12-09 · Navigation takes the developer's own content**: an `AppBar` took a string as its title and at most
  three `IconButton`s as its actions, and a `NavItem` took one of the twenty-five curated `Icons`, so no icon pack's
  glyph, avatar or logo could sit in a bar or a destination. `AppBar`'s title, leading and actions are now nodes, with
  no cap on the actions, and `NavItem`'s `Icon` and `SelectedIcon` are nodes; the bar and the rail hand the content the
  ink and the icon size they used to stamp on their own glyphs. The title stays the screen's level-1 heading through its
  box: the bar wraps it in `MergeSemantics(title, headingLevel: 1)`, a parameter `MergeSemantics` gains, which the web
  writes as an `h1` for a title that is phrasing content and as a `div` with `role="heading"` for one that holds a
  box, and Photon writes as a heading stop. `NavigationRail` takes `leading` in its constructor. No conversion to a node
  is kept beside the old shapes, so `Icons.Mail` becomes `Icon(Icons.Mail)` at every `NavItem`
  ([#1611](https://github.com/eQuantic/equantic-ui/issues/1611), of #1549), and the catalog guard's navigation baseline
  loses the `glyph` entries #2001 listed for it. The route-naming half of Flutter's `namesRoute` is #2003. Proposed and
  archived through OpenSpec (`openspec/specs/catalog-customization`, `openspec/specs/screen-reader-parity`).
