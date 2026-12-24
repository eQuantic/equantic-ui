## Context

- A carry asks, on every move, which holder is under the pointer: a `DropZone` or a `Sortable` of the item's group. In a
  browser that was the first holder found going up from each element of `document.elementsFromPoint`, all of them in turn,
  so an element in front that belongs to no holder was passed over. On Photon it was the last region of the frame whose
  box holds the point.
- The listeners and the gesture detectors already have a hit test that answers "what does a pointer reach here", one on
  each target (#1562, #1563, #2321): `ListenerHits` over the frame's `PointerTarget`s, and `elementsFromPoint` with
  `isSolid` in the browser.
- The guard and the report are once per place, which the documentation promises: each report builds the component again.

## Prior art

**Flutter.** `DragTarget` wraps its child in a `MetaData` with `HitTestBehavior.translucent`, and `_DragAvatar.updateDrag`
reads the targets off the path of one hit test of the view at the pointer (`hitTestInView`), topmost first, so a target
behind something opaque is not on the path and is never entered. The feedback that follows the pointer is under an
`IgnorePointer`. A target is asked once as the item enters it (`onWillAcceptWithDetails`), and `onMove` runs on every move
over it. Source: [`drag_target.dart`](https://github.com/flutter/flutter/blob/master/packages/flutter/lib/src/widgets/drag_target.dart).

**Blazor.** It has no carry of its own: an app handles the browser's `dragenter`, `dragover` and `drop`, which the browser
sends to the element in front, and which bubble to what holds it. Source:
[the browser's event delegation](https://github.com/dotnet/aspnetcore/tree/main/src/Components/Web.JS/src/Rendering/Events).

**.NET MAUI.** `DropGestureRecognizer` sets the platform's own drop listener on the view (`IOnDragListener` on Android), so
what covers a view is the platform's to answer. Source:
[`DragAndDropGestureHandler.cs`](https://github.com/dotnet/maui/blob/main/src/Controls/src/Core/Platform/Android/DragAndDropGestureHandler.cs).

**What this does.** Flutter's rule: a holder is hit as its `DragTarget` is, translucent, on the path a press there would
take. It differs in two things. Which holder answers is still decided by the group before the guard is asked, so a holder
of another group on the path is passed and the one around it is asked. And the guard is asked once per place rather than
once per entry, since a place is a time and a day here, and Flutter's `onMove` leaves the snapping to each app.

## Decisions

### 1. One hit test, the listeners'

On Photon a holder becomes a `PointerTarget` that hears, with the translucent behavior, so `ListenerHits` answers for it as
for a listener. A frame that holds no listener, detector or holder still records nothing. In the browser `holderUnder`
(`carry.ts`) goes down from the topmost element: it asks the holders around the element, the innermost first, and stops at
the first element that draws or answers. `isSolid` moved to `solid.ts`, where both read it.

Rejected: comparing the holders' regions with the pressables' and the panels'. It would be a second answer to the question
the listeners' hit test answers, and it would miss what only paints, a card over a zone.

### 2. What a holder holds is inside it, and a panel is not

A block of the zone, painted over the point, does not keep the drop from its own zone: it is in the zone's subtree, which
is on the path. An anchored panel is drawn over the page though it hangs from an element inside the zone, so it covers the
zone, as it covers a listener (#2321). The carried item is dimmed where it stood and stands over nothing.

### 3. A place is told apart by the corner before it is kept inside

`ZonePlacement.Carried` is the snapped corner without the bounds. The app is still handed `Position` kept inside the zone,
so nothing it stores changes; what changes is how often it is asked. An axis without a step goes on past the edge only in a
zone with no steps at all: in a day stepped by the half hour, an event as wide as the day would otherwise be a new place at
every pixel the pointer goes across.

Rejected: Flutter's split, a report on every move beside the guard on entry. `OnHovered` builds the component again, so it
would build a week on every pixel, which is what a report per place is for. Rejected too: comparing `Pointer`, which would
do the same.

### 4. The keyboard's carry does not change

A key moves an item inside the zones alone, so a place is told apart by where it is.

## Risks / Trade-offs

- [An app that paints its sign over the zone from outside it] → the sign covers the zone. Upgrading says to paint it
  inside, as the wiki's example does.
- [In a browser the layer a `Stack` puts around an empty box takes a dropped file, so a target under it hears nothing] →
  it is #2865, a press meets it too, and the browser test names it.
- [A frame with a holder records every node after it] → the same record a listener starts, one entry a node.
