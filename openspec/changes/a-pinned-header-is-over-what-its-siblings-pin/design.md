# Design

## Prior art

- **Flutter** answers it by paint order. `RenderViewportBase.childrenInPaintOrder` runs from the last sliver to the first
  under `SliverPaintOrder.firstIsTop`, the default, and `RenderSliverMainAxisGroup.paint` walks its slivers from the last
  to the first. A bar, the first sliver, is painted after every section below it, so a section's header goes under it.
  What it costs: the order is by position alone, so a pinned header that is not the first sliver goes under the pinned
  ones before it and over the ones after it, and an app that wants otherwise sets the viewport's `paintOrder`.
- **Blazor** leaves it to the author, whose page writes its own CSS and repairs it with a `z-index` by hand. **.NET MAUI**
  composes no pinned headers in one scroll view, so the question does not come up there.
- **Photon** paints a node's other children first and its pinned ones after them (#2160). A bar in a column is therefore
  over every header its siblings hold, at any depth.

The web is held to Photon's order, since both realize one tree.

## Where the web's order is decided

CSS gives one number a stacking context, so Photon's order has to be said in numbers: a header is one step lower for each
box above its own that holds a pinned header beside the branch it is in. Two headers in sections side by side can carry
numbers Photon's order would swap, and they never overlap, because a sticky box stays inside its section.

Considered, in this order:

1. **A section that holds a pinned header is a stacking context (`isolation: isolate`).** One declaration and exactly
   Photon's order. Refused: an overlay is lowered where it is written, with no portal, so a menu or a dialog opened from a
   row would be trapped inside the section, under the bar.
2. **A stylesheet rule on `:has(> [data-eq-pinned]) > :not([data-eq-pinned])`, one per level.** No script. Refused on a
   measurement: on a column of 3,000 rows, chromium appended a row in 1.0 ms without the rules, and with eight levels of
   them had not finished sixty appends in a minute and a half.
3. **The lowering counts.** The number would be in the served page. Refused: whether a child is a header is known only
   once the components there are built, so each container would read what its children lowered to, and a component whose
   root an ancestor has read cannot be lowered alone again (#1455). Counting only the headers written directly would leave
   out an app's own bar, which is a component.
4. **The runtime reads the document after the pass, chosen.** The anchor offset and the scrolled state are already read
   there, for the same reason. It writes on the header how many it stands under, `data-eq-under` and `--eq-under`, as
   `--eq-collapse` is, and the theme's sheet subtracts it. Nothing the lowering emits changes, and the runtime never
   writes or takes away a `z-index`, which an element the reconciler reuses may carry from the app.

What it costs: until the page hydrates, two headers that meet are drawn as they were. They meet only once the view has
scrolled.

A page with one pinned header reads no style. With more, the pass reads one computed `position` a header, the `display` of
its parent, and walks its ancestors. All of it is read before anything is written.

## A layer written inside a header

A header is a stacking context, so a dialog, a menu or a tooltip written inside one reaches no higher than the header. One
step under the bar, a section's header would have taken its dialog under the bar too. The sheet puts a lowered header at
109 while a layer inside it is open: over every pinned header, under floating chrome (110). It is a rule and not the
runtime's, because a tooltip opens on hover with no pass. A layer that stays mounted while closed is told by the class that
hides it.

While that layer is open, a header that is being pushed off is over the bar with it.

Measured on 60 sections of 50 rows, in chromium and in firefox: appending a row takes 0.05 and 0.17 ms with the rule, as
without it (0.05 and 0.18).

## Lower bound

A layer never goes below 10. Elevation lifts content to 5 at most, and a pinned header stays above it.

## The first window

`CrossAxisExtent` already reads a fixed `Width` before its guess (#2066). `MainAxisExtent` does the same with `Height`. A
`Fill` or hugging height says nothing before layout, and keeps the guess.
