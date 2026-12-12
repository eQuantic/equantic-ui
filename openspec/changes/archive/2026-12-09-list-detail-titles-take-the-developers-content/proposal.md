## Why

#2086 is the last content half of #1551 (lists and tables take the developer's own content), split from #1615 because
`ListDetail` draws its titles through `AppBar`, whose title became a node in #1611. Until it moves,
`ListDetail.Title` and `ListDetail.ListTitle` are the two entries of the lists-and-tables catalog baseline still
waiting on a slice: a pane's title can only be a string, so an app cannot put a count badge, a glyph or its own
logo there, while the same app can in every `AppBar` it builds itself.

## The decision it extends

The titles become BUILDERS, as the panes they title did in #366 (Edgar's decision, 2026-09-23), and for the same
reason: one node instance cannot live in both shapes of the `AdaptiveNode`.

- `ListDetail` builds BOTH shapes (compact and wide) under one `AdaptiveNode`, and the web mounts both.
- `ListTitle` is drawn in both shapes (compact with nothing chosen, and the wide list pane), and `Title` in both
  (the compact detail, and the wide detail pane).
- So each title is `Func<VisualNode>?`, called once per shape that shows it, each call returning a new tree, and
  `ListDetailTests.NoNodeIsReachableByTwoPaths` stays as it is.
- They are constructor parameters, `listTitle` and `title` after `detail`, so the factory, which mirrors the
  constructor, reaches them: content is a constructor parameter in every component of the catalog.
- A string still reads, through the lambda: `title: () => "Inbox"` converts on the lambda's return, and the
  conversion crosses to the twin's `VisualNode.fromString` as every other string node does.
- The break: `Title = "Inbox"` no longer compiles, and an `onBack` or a `style` passed by position is passed by
  name. One migration section on Upgrading carries it.

**Considered and rejected: nodes, as #2086 was first written** (`VisualNode?`, a string converting at the
assignment). `Title = "Inbox"` is then ONE `Text`, made once by the implicit conversion, and the component hands it
to both shapes: `NoNodeIsReachableByTwoPaths` fails on it in both of its cases. For a stateful title of the app's
own (a live unread count) the two paths are two mounts on the web, one instance drawn in the hidden shape, the
defect #366 measured. Passing would mean narrowing the guard, and a guard does not narrow so a design can pass.

## What Changes

- **`ListDetail`**: `Title` and `ListTitle` become `Func<VisualNode>?`. Each shape calls the builder for the pane it
  draws and hands the result to that pane's `AppBar` as its title, so the bar's own work (the title type, one line,
  the title colour, the screen's one level-1 heading through `MergeSemantics`) applies to whatever the app built.
  Null still draws no bar.
- **The catalog baseline**: `ListDetail.ListTitle` and `ListDetail.Title` leave
  `tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/lists-and-tables.baseline.txt`, regenerated with
  `EQ_UPDATE_CATALOG_CUSTOMIZATION=1`, and only those two entries leave.
- **The twins**: `ListDetail.ts` and the factory's twin are regenerated, never hand-edited. The `UI.ListDetail`
  factory mirrors the constructor, so it takes `listTitle` and `title` too.
- **The `equantic-native` template's list-detail shell** sets its titles through builders, in the same pull request.
- **Documentation**: the wiki's Components page (five languages) shows the builder form, and Upgrading (English and
  Portuguese) carries the migration under "To 0.2.0-preview.81", the release after the one this change missed:
  `ListDetail(list, detail, back) { ListTitle = "Inbox" }` becoming `ListDetail(list, detail, listTitle: () => "Inbox",
  onBack: back)`.

## Proof

- `listTitle: () => "Inbox"` crosses to the twin's `VisualNode.fromString`: read in the transpiled module of a page that
  sets it, while the twin's pinned `ListDetail` calls the builder in each pane.
- A stateful title of the app's own mounts once per shape, on the web and on Photon, and the test fails on a version
  that builds the title once and hands the one instance to both shapes.

## Capabilities

### Modified Capabilities

- `catalog-customization`: a list-detail's titles are the developer's content, built per shape.

## Impact

- `src/eQuantic.UI.Components/ListDetail.cs` and `PublicAPI.Unshipped` of Components.
- Tests: `ListDetailTests` on both targets gain a title that is a node of the app's own (a `Row` of a glyph and a
  text) and a stateful title probe built once per shape, and keep `NoNodeIsReachableByTwoPaths` unchanged.
- Call sites that set the titles today: the tests on both targets and the `equantic-native` template's list-detail
  shell (`.shells/list-detail/AppShell.cs`), whose template tests build and walk it.
