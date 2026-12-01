## Why

Closes #2065, the A slice of #1557 (a scroll view is composed of slivers, and a list and a grid inside it build
only what is visible), under #191 (the layout protocol), in the 1.0.0 milestone. `ListView` builds only the rows
in view, but the capability lives inside it: there is no contract another component can implement, so a list and a
grid cannot share one scroll view, and the `RenderSliver` row of `docs/FLUTTER-PARITY.md` reads PARTIAL for exactly
that. #2066 (a grid) and #2067 (a box) are slivers of the same protocol, and #1558 (a header that stays pinned,
floats or collapses) is one more.

## What Changes

- **The sliver protocol, written once in C#.** `SliverConstraints` say what a sliver receives from its scroll view:
  how far the view has scrolled into it, and how much of the viewport remains to paint, with the overscan the view
  keeps built beyond each edge. `SliverGeometry` says what it answers: the extent it occupies along the scroll axis,
  how much of it is in view, and the range of children it builds. An abstract `Sliver` lays itself out for its
  constraints and builds what they show, and an app writes its own by deriving from it.
- **`CustomScrollView(slivers)`** runs the protocol in its build: from the `ScrollView`'s offset and viewport, it
  lays each sliver out after the extents of those before it, builds only what each shows, writes the rest of each
  extent as spacers, so the scrollbar and the farthest offset are those of the whole content, and builds again only
  when a sliver's built range moves.
- **`SliverList(count, itemBuilder)`** of a fixed `itemExtent`, or of an `itemExtentBuilder` that answers each
  item's extent by index (Flutter's `ListView.itemExtentBuilder`).
- **`ListView`** is a `CustomScrollView` of one `SliverList`, and behaves as it did.

What a developer writes:

```csharp
CustomScrollView(slivers:
[
    SliverList(count: 10_000, itemExtent: 44, itemBuilder: Row),
    SliverList(count: sections.Count, itemExtentBuilder: i => sections[i].Height, itemBuilder: Section),
])
```

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scrolling`: a scroll view composed of slivers, a list that builds only what is visible, and `ListView` as a
  scroll view of one list.

## Impact

- **Components** (`eQuantic.UI.Components`): `Sliver`, `SliverConstraints`, `SliverGeometry`, `CustomScrollView`,
  `SliverList`, their factories in `UI.cs`, and `ListView` rebuilt on them. The public surface grows; `ListView`'s
  stays as it is.
- **Runtime**: the components' transpiled twins, regenerated. Nothing written by hand.
- **The web realizer, Photon, eqc, the SDKs, the templates**: untouched. The protocol runs in the build, on the
  `ScrollView`'s existing offset and viewport channels.
- **Docs**: `docs/FLUTTER-PARITY.md` (the `RenderSliver` row to SAME with its difference, rows for
  `CustomScrollView` and `SliverList`), the wiki's Components page in every language it is written in, a ledger
  entry.

No break: `ListView`'s constructor, factory and behaviour stay.

## Principles

- **1, never a platform artifact**: a list of a million rows is C#, and no line of JavaScript windows it.
- **4, written once**: the protocol and its slivers are components, transpiled, so both targets run the same code.
- **6, Flutter**: `CustomScrollView`, `SliverList`, `SliverConstraints` and `SliverGeometry`, with the difference
  the design states.
