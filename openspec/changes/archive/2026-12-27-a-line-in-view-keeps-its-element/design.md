## Prior art

- **Flutter** keeps the children of a sliver in a map by index (`SliverMultiBoxAdaptorElement._childElements`), so the child of
  a row that stays in view is the same one after a scroll, and an app writes no key for it.
- **Blazor**'s `Virtualize` draws each item with the app's template and names none, so an app that wants the rows kept writes
  `@key` in its template.
- **.NET MAUI**'s `CollectionView` is the platform's list, which gives the view of a row that left to one that comes in.
- **VS Code** keeps the lines it has drawn in a collection that starts at a line number (`RenderedLinesCollection`): a scroll
  takes lines off one end and puts new ones at the other, and moves the ones between.

## Decisions

**The row is named by its index, as Flutter's is.** A key by the line of the document would keep a line's element as lines come
in above it, and would leave the rows of no line (a diff's padding, a folded run) with names of their own to invent. A scroll is
what happens at sixty steps a second, and an index answers it. An edit that adds a line writes the rows below it, as before.

**The marks' layer stays, empty, rather than the lines moving out of it.** It costs a block one element for its layer and one for
its stack, and only where the block can be marked: one that stands alone and has no mark, no active line and no selection is
written as it was.
