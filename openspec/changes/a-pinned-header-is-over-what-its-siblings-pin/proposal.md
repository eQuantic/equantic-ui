# Proposal

Closes #2337 and #2690, two Bugs under #2069 and #2498, and #2748, a third met while proving the first.

## Why

Three answers of a scroll view differ from what the page says, on one target or on both.

- **On the web, a section header pushed off is drawn over the bar it was pinned under.** Every pinned header is lowered
  at `z-index: 100`, and the section between two of them is no stacking context, so an app bar and the header of a
  section after it meet on one number and document order decides. In the sample's `/field-guide`, `Mammals`, pushed up
  by `Birds`, covers half the toolbar's title.
- **On Photon, a header a component builds is painted under the rows.** Photon raises a child whose own source is a
  `Pinned`, and a component's source is the component. An app's own bar is a component. It pins where it should, and the
  rows are drawn over it and take its presses.
- **A view of a fixed height builds its first window against a guess.** Until its viewport is reported a view hands its
  slivers 800 points, whatever height it states, so a view 1400 points tall is served with a blank at its end.

## What Changes

- **The runtime counts what each pinned header stands under once the page is written**, one for every box above its own
  that holds a pinned header beside the branch it stands in. That is the order Photon paints in. It is read from the
  document, so a header a component builds, or one in an adaptive arm, counts as one written there. The theme's sheet lowers the header by the count, and lifts it while a dialog, a menu or a
  tooltip written inside it is open.
- **Photon raises a header held by components and by wrappers that draw no box**, as it already pins one.
- **A view's fixed height is its viewport until the viewport is reported**, as its fixed width already is. The guess is
  for a view that states none, and `ListView` follows, being one of them.

Nothing an app writes changes, and no public surface moves.

## Impact

- `eQuantic.UI.Runtime`: a new `shared/pinned-layers.ts`, run after each pass beside the anchor offset.
- `eQuantic.UI.Web`: two rules of `ThemeStylesheet`.
- `eQuantic.UI.Native.Components`: `EmitVisitor.EmitChildren`.
- `eQuantic.UI.Components`: `CustomScrollView`, and its transpiled twin.
- `openspec/specs/scrolling`, the wiki's lists page.
- Follows `docs/PRINCIPLES.md`: one behaviour on every target, and the mechanism the runtime already has.
