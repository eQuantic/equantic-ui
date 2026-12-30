# Proposal

Closes #3353, a Bug under #3142.

## Why

In a browser an `InView` whose child mounts off screen reports `false` once, at once. Photon says nothing, and the
vocabulary's own documentation says why: not on screen is what a component takes its child for until it hears otherwise.
An app that counts a departure, or that pairs each `false` with a `true`, is right on a phone and wrong on the web.

Reading the two halves side by side for it, and asking a real browser, found seven more places where they answer
differently or do not answer at all. They are the same promise, so they are corrected here:

- a child that became another element (a paragraph that is a heading now) was told `true` again in a browser, or was never
  told it had gone,
- a child that only touches the window, as a section under one that fills it does, was on screen in a browser at a
  threshold of 0, and nothing was said when it came in,
- a child that draws no box of its own, another `InView` or an adaptive node, was never on screen in a browser,
- a component inside an `InView` that drew itself alone as another element was never heard of again in a browser,
- a `Threshold` that is no part, 50 for a half, threw inside the browser's commit and left every `InView` of the page after
  it unwatched, and never reported on Photon,
- a child drawn out of the window by a transform was on screen on Photon, where its layout stands,
- a child with no area, the empty mark at the end of a list, was never on screen on Photon, and one that shows whole could
  miss a threshold of 1 there by the last digit of a sum.

## What Changes

- **An `InView` says nothing until its child is on screen.** Its first report is `true`, on every target.
- **What it said last stands while its child becomes another element**, so it says `false` when the new one is not there
  and nothing when it is.
- **It answers for what its child draws**: the box inside a child that draws none, the element that is there now, and the
  place a transform puts it at.
- **To show is more than to touch**, and a child with no area is on screen where it stands, as a browser answers for it.
- **`Threshold` refuses a number that is no part of the child**, under 0, over 1 or NaN, where it is written and with the
  reason, in the browser as on the server.

## Impact

- `eQuantic.UI.Runtime`: `shared/in-view.ts`, the vocabulary's twin of `InView`, and `dom/first-box.ts`, the walk to the
  first box drawn that the focus ring and `Measured` each had.
- `eQuantic.UI.Native.Components`: `InViewSurface`, which now says how much of a child shows, in the window's space.
- `eQuantic.UI.Primitives`: `InView.Threshold`'s accessor. No signature changes.
- `openspec/specs/scrolling`, the wiki's page on layout, links and overlays, and Upgrading.
- What an upgrading app may meet: a handler no longer hears the `false` at mount in a browser. One that used it to learn
  that its child is off screen starts from that instead. A `Threshold` out of range throws where it is written.
- Follows `docs/PRINCIPLES.md`: one answer on every target, and a refusal where a value is written in place of a silence
  where it is read.
