# Proposal

Closes #2641, a sub-issue of #2498.

## Why

`ScrollView.Offset` is documented as where the view starts, read when it is first drawn and never again, and a component
that moves its view later asks with `Request`. Photon read the node's offset on every layout until something wrote one on the
view's position, so a page that built its view again with another offset, with nobody scrolling in between, moved on
desktop and mobile. The web applied the offset once, to the element the view's position adopts, and adopted an element
only once the view had an offset, a request or a callback: one drawn at 0 that asked for nothing took the first offset it
was built with later for its first, and moved there, from wherever the reader had scrolled it.

Two of the SDK's own Photon tests moved their page that way, so the difference was in the tests as a feature.

## Prior art

- **Flutter**: `ScrollPosition` holds its pixels. `ScrollPositionWithSingleContext` takes them from the controller's
  `initialScrollOffset` when it is created, a controller built again with another one changes nothing, and `jumpTo` moves
  the view. Content that ends before the pixels brings them back into the range, and content that arrives later does not
  take them out again.
- **MAUI**: `ScrollView.ScrollX` and `ScrollY` are read only, and `ScrollToAsync` moves the view.
- **Blazor**: the browser's element keeps `scrollTop`. An assignment is clamped to what the content can scroll then.

Here the telling stays data in the tree, as everything a component says to a realizer is: `Offset` starts the view and
`Request` moves it.

## What Changes

- On Photon the first frame that draws a scroll view writes the node's `Offset` on the view's position, and only the
  position says where the view stands from then on. The layout reads it and writes nothing: a frame measures a view more
  than once, and the paint walk writes what the node it keeps says.
- On the web every scroll view's position adopts its element, one that asks for nothing too, and keeps where the view
  stands. An element handed from another view is scrolled to its own start, and one that replaces the view's own to where it
  stood.
- On the web a page's own scroll views start at their own offsets when a navigation brings it. A sidebar each page builds
  kept its place from page to page, because the reconciler handed the next page the same element, and so did the page's
  body, which opened where the last one was left. A sidebar that keeps its place is the layout's (`UseLayout`).
- On both, a view that turns to the other axis starts at the offset it is built with then, and a request it honoured stays
  honoured. On Photon an `Offset`, or a request's, that is no finite number, a fraction of a range that is still 0, is 0, as
  a browser reads it.
- **BREAKING** (experimental track): `ScrollRegion.Fallback` and the `fallback` of `ScrollClock.ScrollBy` go. They carried
  the node's offset to the host for a view nothing had moved, and no view is without its own now. `ScrollClock.Settle`
  takes the view's `LayoutNode`, which says where it stands in the new `LayoutNode.ScrollOffset`.
- A view opened past the end of its content stands at the end and stays there when more content arrives. Photon went on to
  the offset once the content held it. The browser did not: it clamps an assignment, and it is given one.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `scrolling`: a scroll view's offset is where it starts, on the web and on Photon.

## Impact

- **Public surface**: the removals above, in `eQuantic.UI.Native.Components` and `eQuantic.UI.Native.Framework`.
- **Developer surface**: none.
- **An app that moved its view with `Offset`** asks with `Request`, which moves it on every target.
- **A web app without a layout** whose pages each build the same sidebar in a scroll view puts it in the layout.
- **Tests**: `ScrollRequestTests` on the Photon host with no window, `node-states.spec.ts` for the web.
