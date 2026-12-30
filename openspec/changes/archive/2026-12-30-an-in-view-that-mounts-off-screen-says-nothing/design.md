# Design

## Prior art

- **Flutter**'s package,
  [`visibility_detector`](https://github.com/google/flutter.widgets/blob/master/packages/visibility_detector/lib/src/render_visibility_detector.dart),
  starts from "not visible": with nothing reported before, a widget that does not show returns before the callback. It
  measures the widget through the transforms of its layers, and takes a fraction within a hundredth of 0 or of 1 as that
  number, "the inexact nature of floating-point arithmetic". A widget with no area has a fraction of 0, always.
- **Jetpack Compose**'s
  [`onVisibilityChanged`](https://github.com/androidx/androidx/blob/androidx-main/compose/ui/ui/src/commonMain/kotlin/androidx/compose/ui/layout/OnVisibilityChangedModifier.kt)
  keeps `lastResult = false` and calls back when the answer is another. It takes the node's corners through the view's
  matrix to the window, rounded to whole pixels, and answers 0 for a node with no area.
- **Blazor**'s
  [`Virtualize`](https://github.com/dotnet/aspnetcore/blob/main/src/Components/Web.JS/src/Virtualize.ts) uses the browser's
  observer as it is, on spacers that may have no height, and depends on their being on screen where they stand.
  **.NET MAUI** has no equivalent.

This design starts where Flutter and Compose do, reads a child where it is drawn as both do, and answers for one with no area
as the browser does. The last differs from both on purpose, for what stands at the end of a list: an empty mark, which an app
puts there to load the next page. It works in every browser today, and answering 0 on both targets would stop it with
nothing said.

## Whose the last report is

The position's, as on Photon. The browser half kept it with the element it watched and dropped the two together, which #1454
asked for between two InViews and nobody had asked for one InView whose child becomes another element. Between two InViews it
still holds, because each has a state of its own: the second starts from "not on screen", and the first keeps what it said
when it is given another element.

Starting from `false` with the state still dropped was the smaller change, and it is wrong: a component told `true`, whose
child becomes another element out of the window, would never be told `false`. Its test fails with that fix in place.

## What is observed

An `IntersectionObserver` answers for one element's rectangle. An element that is `display: contents` has one of 0 by 0 that
no scroll moves. The marker stays on the child's element, which is what the lowering knows, and the observer is given the
first box drawn inside it. The styles choose it: an adaptive node's document may hold every arm, and a picture of two modes
holds both, one of them displayed. That box is followed by a `ResizeObserver`, because it has no size once another takes its
place, and by the window's own resize.

A component below an `InView` that draws itself alone may write another element, with the marker on it and no pass that
declares the InView. After each write the positions that watch an element are asked whether it is still in the page, two
flags each, and one that is not looks for the element that carries its id.

Considered: a box around the child that the InView draws itself, as `Measured` has. It would answer all of it with nothing to
follow, and it would lay out: a child in a grid or a line of a flex would no longer be its item, and an `InView` takes no space.

## Touching

An observer made with a threshold of 0 counts an element whose edge is on the window's edge, and says nothing more when a
pixel of it comes in, since it crossed no threshold. Asked for the smallest part there is, it answers `false` at the edge and
`true` one pixel in, in chromium and in firefox alike. An element with no area has a part of 1 by the specification whatever it
is asked for, so it is still on screen at the edge.

Photon compares in the same way: under a sixty-fourth of a pixel, the finest length a browser lays out, is touching, and
within one of whole is whole. The second is what a threshold of 1 needs. The two edges of a child are each a sum of singles, and
a child 11.7 tall at 2.1 was less than whole in the last digit.

## Where a child is drawn

Photon's walk compared the child's layout with the window. Its input already finds where a node is drawn, through every
transform around it, and a pressable already reads the one its child draws itself under, so the same place is asked for the child and for each clip around it, and what shows is kept in the
window's space. The rule for a child larger than its room still reads sizes as they are laid out, on both targets, so that an
entrance that scales a child changes where it is and not what it is asked for. A drag that has not settled is not followed: the
offset is the finger's, and is gone when it lifts.

## The threshold

Refused in the accessor, as `Pinned.CollapseExtent` is, and in the twin with the same words. A clamp would take 50, which is
somebody's half, for "all of it".
