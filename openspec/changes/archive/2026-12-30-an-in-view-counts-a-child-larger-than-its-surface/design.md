# Design

## Prior art

- **Flutter** has no such node in its framework. Its team's package,
  [`visibility_detector`](https://github.com/google/flutter.widgets/blob/master/packages/visibility_detector/lib/src/visibility_detector.dart),
  reports `visibleFraction`, the visible area over the widget's own, every time it changes. A widget three windows tall
  never passes a third, and each app that wants "half of the screen" has to work it out from `visibleBounds`.
- **Jetpack Compose** met the same case and answered it in the framework.
  [`onVisibilityChanged(minFractionVisible)`](https://github.com/androidx/androidx/blob/androidx-main/compose/ui/ui/src/commonMain/kotlin/androidx/compose/ui/layout/OnVisibilityChangedModifier.kt)
  compares `fractionOfElementInside`, the visible area over the smaller of the two areas, the element's and the window's.
  An element that covers the window is wholly visible. What it costs: areas are compared, so a column of 672 in a window
  of 1440 reaches 47% at the most, and at 0.5 it is never reported however tall it is.
- **SwiftUI** has
  [`onScrollVisibilityChange(threshold:)`](https://developer.apple.com/documentation/swiftui/view/onscrollvisibilitychange(threshold:_:)),
  half by default, "the amount required to be visible within the viewport". Its documentation says nothing of a view
  larger than the viewport.
- **Blazor and .NET MAUI** have no equivalent. Blazor's `Virtualize` watches its spacers with an `IntersectionObserver`
  of its own, with no part asked for.

This design takes Compose's idea, that a child cannot be asked for more than its room shows, and asks it of each axis.

## The rule

    needed = threshold × most(width, room across) × most(height, room down)
    most(length, room) = room < length ? room / length : 1

A child is on screen when the part of its area that shows is at least `needed`. Where it fits, both factors are 1 and
`needed` IS the threshold, to the bit, so nothing about such a child changes. Where it is taller, `needed` of its area is
the threshold's part of the room's height over the child's whole width.

The rule asked for was "that part of the child, or that part of the surface, whichever comes first". This is it, with the
surface measured by what the child can take of it. Measured by its area instead, the column above would stay unreported,
which is the case the issue is about.

A room is taken to be one pixel short of itself. A length laid out on a fraction of a pixel is rounded on its way through
a browser's rectangles and through the engine's singles, and a child that fills its room must reach a threshold of 1.

It is written once, `InViewThreshold` in `eQuantic.UI.Primitives`, `[TwinIsTranspiled]` as `PanelPlacement` is. Photon
runs the C# and the browser its twin, and each target only reads the boxes.

## The room

The room is the window, cut to every scroll view around the child, each at the size it is laid out at. That is not the
part of them in sight, which is what the child's visible area is cut to: a list half out of the window has room for a whole
card, and measured against the part in sight a small card would count for filling the sliver of the list that shows.
Photon kept one rectangle for both, and keeps the two apart now (`InViewSurface`).

A box that only clips takes nothing from the room. It hides a part of its child for good, and nobody scrolls to it. A table's
bands and a panel cut to the room its window has do scroll, and count as scroll views.

## The web

An `IntersectionObserver` is made with the part it compares with, so the part is worked out before it: from the child's
rectangle, the document's client size and the client size of each box that scrolls the child. Each is taken at the size it
is laid out at, as Photon takes it. A child is often mounted inside an entrance that scales it, no size is heard when that
ends, and a part worked out while it was drawn smaller could be one the child never shows. The rectangle has no way back
from a scale of nothing or a turn, so the element's own `offsetWidth` and `offsetHeight` are read, and the rectangle, which
keeps the fraction of a pixel, only where the two agree.

Considered:

1. **Observe at many thresholds and compare in the callback.** One observer for good. Refused: the callback runs at each of
   the steps while the child crosses the window, and it still says nothing when the window or a scroll view changes size
   with the child's part unchanged.
2. **A `rootMargin`, or the child's leading edge.** A sentinel at half the height answers for a tall child alone, and for one
   direction.
3. **Observe again at the part it needs when that part changes, chosen.** A child that fits needs its threshold whatever
   its size, so its observer is never replaced. A `ResizeObserver` hears the child and the boxes that scroll it, and one
   listener the window. A new observer reports at once, and what was already reported stands, so a change that alters
   nothing says nothing.

The boxes are followed where the InView is first watched, and not from the resize callback: a box around another that is
first observed inside one is reported undelivered, as an error of the page.

What it costs: an `InView` with a threshold reads its rectangle, and the style of what is around it, when it is mounted
and when one of those sizes changes. One with no threshold, where any sliver counts, reads and follows nothing.

What it leaves: a box around the child that begins to scroll only later is measured the next time a size is heard, and its
own size is not followed. Every scroll view of the vocabulary scrolls from the moment it is written.

## What stays as it was

The browser tells an `InView` "not visible" once when it is mounted off screen, and Photon does not. That is not this
issue's.
