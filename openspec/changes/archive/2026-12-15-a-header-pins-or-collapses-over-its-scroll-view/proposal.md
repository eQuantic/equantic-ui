## Why

Closes #1558 (a header stays pinned, floats or collapses as the scroll view under it moves), a sub-issue of #191 (the
layout protocol: LayoutBuilder, authorable constraints, custom layout delegates, a sliver contract), one block of the
1.0 block catalog. #2065 gave `CustomScrollView` a sliver protocol and one sliver, `SliverList`. A header that collapses
into a pinned toolbar, and a section header that stays above its own section and is pushed off at its end, are the two
slivers every grouped list and every detail screen asks for next, and today an app can only write a `Pinned` that
sticks for the whole page on the web and never lets go on Photon.

This change delivers the issue's "done when": an app bar that collapses into a pinned toolbar, and a sticky section
header, on the web and on Photon. The third behaviour the title names, a header that FLOATS back on any scroll toward
the start (Flutter's `floating`, and `snap` after it), is designed in `design.md` and ships as its own slices, #2158
and #2159: see "Slicing" there.

## What Changes

- **`SliverPersistentHeader(child, maxExtent, minExtent, pinned)`**, a sliver of `CustomScrollView` (Flutter's
  `SliverPersistentHeader`). It occupies `maxExtent` along the axis; pinned, it collapses to `minExtent` and stays; not
  pinned, it collapses and then scrolls away. Its extents are the app's statement, as `SliverList`'s are, never a
  measured child.
- **`SliverMainAxisGroup(slivers)`** (Flutter's), the section: a pinned header in it stays above the group's own
  slivers and is pushed off when the group ends, and a group out of the cache builds nothing.
- **`SliverAppBar(title, leading, actions, flexibleSpace, expandedHeight, pinned, style)`** and
  **`FlexibleSpaceBar(background, collapseMode, expandedTitleScale)`** with **`CollapseMode`** (Flutter's three): the
  app bar's toolbar stays at the top while the bar collapses, its one title shrinks from the expanded scale into the
  toolbar, its background fades and moves by the collapse mode.
- **`BoxStyle.Collapsed`**, a `StyleDiff` a box blends into in proportion to how far its nearest collapsing header has
  collapsed, continuously, with nothing rebuilt: on the web the runtime's existing per-frame scroll listener writes one
  number on the header and the box's declarations interpolate on it; on Photon the emit walk interpolates in the frame
  it already draws.
- **`Pinned.CollapseExtent`**: how much of a header scrolls away before it pins. Its pinned position is
  `Offset - CollapseExtent`, which is the geometry of a collapsing header on both targets.
- **The sliver protocol widens** with Flutter's names: `SliverConstraints.Overlap` (the extent the pinned headers before
  a sliver keep over the viewport's start, so a section header pins under the app bar) and
  `SliverGeometry.MaxScrollObstructionExtent` and `SliverGeometry.Inner` (a group's slivers' own geometries, so a list
  windowing inside a section rebuilds the view).
- **Photon's pinning agrees with the web's**: a pinned header is released at the end of its parent, a pinned header
  nested in another pins inside it, and the pin applies at every offset. That a pinned header paints and takes input above
  the siblings scrolled under it was #2160, a Bug of shipped behaviour the realizers session fixed in #2171, which
  this branch carries.
- **BREAKING: `AppBar.Scrolled` goes.** The bar's box declares its scrolled look as a `BoxStyle.Scrolled` diff (#1770),
  so a bar in a `Pinned` or a `SliverAppBar` follows its scroll by itself. Migration: delete `Scrolled = …` from an
  `AppBar`, and put the bar in a `Pinned` (or write a `SliverAppBar`) for it to follow the scroll.

What a developer writes:

```csharp
CustomScrollView(slivers:
[
    new SliverAppBar(
        title: "Field guide",
        actions: [IconButton(Icon(Icons.Search), "Search")],
        flexibleSpace: new FlexibleSpaceBar(background: Image("/guide/cover.jpg", width: 1200, height: 400)),
        expandedHeight: 200,
        pinned: true),
    .. families.Select(family => new SliverMainAxisGroup(
    [
        new SliverPersistentHeader(SectionTitle(family.Name), maxExtent: 40, pinned: true),
        new SliverList(family.Species.Count, i => SpeciesRow(family.Species[i]), itemExtent: 56),
    ])),
])
```

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scrolling`: a header sliver that pins or collapses, a group that releases its header at its end, an app bar that
  collapses into its toolbar, the protocol's overlap and obstruction, and Photon's pinning released at its parent's end.
- `interaction-states`: a box blends into its `Collapsed` diff as its header collapses, on both targets, with nothing
  rebuilt.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `Pinned.CollapseExtent`, `BoxStyle.Collapsed`, `CollapseMode`. The
  public surface grows; `PublicAPI.Unshipped.txt` moves, and `enum-values.baseline.txt` gains `CollapseMode`.
- **Components** (`eQuantic.UI.Components`): `SliverPersistentHeader`, `SliverMainAxisGroup`, `SliverAppBar`,
  `FlexibleSpaceBar`, an internal `NavigationToolbar` that `AppBar` and `SliverAppBar` share, the widened
  `SliverConstraints` and `SliverGeometry`, `CustomScrollView`'s layout loop shared with the group. `AppBar.Scrolled`
  is removed (`*REMOVED*` lines in `PublicAPI.Unshipped.txt`). The slivers and `FlexibleSpaceBar` take no factory, as
  #2065's slivers take none: they are the protocol's parts, not nodes. The `Pinned` factory takes `collapseExtent`,
  so a header of the app's own reaches the new knob where it is written.
- **The web realizer** (C# `WebLoweringVisitor` and its TypeScript twin `lowering.ts`): the negative sticky top, the
  collapsed family of atomic declarations, the collapse extent marker. **The runtime**: `scrolled-pinned.ts` writes each
  collapsing header's fraction in the pass it already runs per frame; `sticky-offset.ts` counts a collapsing header at
  its collapsed extent.
- **Photon** (`eQuantic.UI.Native.Framework`, `eQuantic.UI.Native.Components`): `PinSticky` releases, descends and
  computes the fraction; the emit walk interpolates `Collapsed` (it paints pinned children last since #2171).
- **eqc, the SDKs, the templates, the developer surface baseline**: untouched. No MSBuild property, configuration
  section or template parameter moves.
- **Samples**: one screen written once, compiled by the dashboard (`/field-guide`) and by the Photon Studio, as
  `Azulejo.cs` is.
- **Docs**: `docs/FLUTTER-PARITY.md` (rows for `SliverPersistentHeader`, `SliverAppBar`/`FlexibleSpaceBar` and
  `SliverMainAxisGroup`), the wiki's Components, Styling and Upgrading pages in all five languages, a ledger entry.

## Principles

- **1, never a platform artifact**: a collapsing app bar is C#; no line of CSS or JavaScript is written by the app.
- **4, written once**: the slivers are components, transpiled; both realizers answer the same arithmetic, and the
  sample is one file compiled for both targets.
- **5, no target's language**: every new name is Flutter's (`SliverPersistentHeader`, `SliverMainAxisGroup`,
  `SliverAppBar`, `FlexibleSpaceBar`, `CollapseMode`, `overlap`, `maxScrollObstructionExtent`), or the vocabulary's own
  (`Collapsed` beside `Scrolled`); `sticky`, `custom property` and `color-mix` stay inside the web realizer.
- **6, Flutter, and then better**: the geometry is Flutter's render objects', and the look does better than its
  per-frame rebuild of the header (the design says how).
- **9, the structural fix**: the toolbar stays at the top by geometry (a pinned header inside the header), not by a
  look that would leave its accessibility frame behind on Photon; a diff a collapse cannot interpolate is refused where
  it is written; the catalog guard is widened to read the slivers rather than trusting them.
- **13, break freely**: `AppBar.Scrolled` goes with no forwarder; `SliverConstraints` and `SliverGeometry` widen their
  positional constructors with no second one kept.
- **15, composed and customized**: `SliverAppBar` composes `Pinned`, `Box` and the toolbar `AppBar` draws; it takes its
  title, leading and actions as nodes and `NavigationTheme` as `style`.

It bends none.
