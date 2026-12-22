- **2026-12-21 · A list-detail's titles take the developer's own content**: `ListDetail.Title` and `ListTitle` were
  strings, so a pane's bar could show only words, while the same app put a glyph, a count or a logo in every `AppBar`
  it built itself. Both titles are now builders, `Func<VisualNode?>?`, which each pane calls and hands to its bar as the
  title, so the bar draws any node in its title type and makes it the screen's heading. They are builders and not nodes
  for the panes' own reason (#366): each title is drawn in both shapes of the `AdaptiveNode`, and one node handed to
  both is one instance mounted twice on the web, which `NoNodeIsReachableByTwoPaths` refuses, unchanged. They are
  constructor parameters, `listTitle` and `title` after `onBack`, so the factory reaches them as it reaches the
  content of every component of the catalog. A string still reads through the lambda, `listTitle: () => "Inbox"`, and
  crosses to the twin's `VisualNode.fromString` ([#2086](https://github.com/eQuantic/equantic-ui/issues/2086), of
  #1551). The lists-and-tables baseline of the catalog guard loses its two `ListDetail` entries. Proposed and archived
  through OpenSpec (`openspec/specs/catalog-customization`).
