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
zone, as it covers a listener (#2321), and so does a dialog or a toast declared inside it. The carried item is dimmed where
it stood and stands over nothing.

The scrim that closes a panel is there to hear a press outside it, and a carry is no press: the item was picked up already.
One that paints nothing lets a carried item through, so what a panel lists, a tray of blocks, is taken out of it onto the
page the person sees. A scrim an app paints (`Anchored.ScrimStyle`) covers the page, as it looks.

### 3. A place is told apart by the corner before it is kept inside

`ZonePlacement.Carried` is the snapped corner without the bounds. The app is still handed `Position` kept inside the zone,
so nothing it stores changes; what changes is how often it is asked. An axis without a step goes on as any other, by the pixel,
but for one with no room for a second such item in a zone stepped on the other axis, which is kept inside there too: a day
stepped by the half hour is one column, an event fills it but for its gutter, and it would otherwise be a new place at every
pixel the pointer goes across. An event with room for a second one beside it does move across the zone, and a week in one zone
reads the day by where it is.

Rejected: Flutter's split, a report on every move beside the guard on entry. `OnHovered` builds the component again, so it
would build a week on every pixel, which is what a report per place is for. Rejected too: comparing `Pointer`, which would
do the same.

### 4. The keyboard's carry does not change

A key moves an item inside the zones alone, so a place is told apart by where it is.

### 5. The pointer is the carry's while it carries

The copy under the pointer is `inert` in a browser, so nothing finds it, and it was also what kept the pointer over the page:
without it the pointer went into an embedded page, whose document took the release, and hovered whatever it crossed, whose
tooltip then stood in the item's way. The copy captures the pointer instead, as a canvas and a surface do. On Photon the host
lets its hover go as the item is lifted, for the same tooltip, and asks the place again over the first frame that shows the
item lifted, so one lifted by a single move that ends over its tooltip is taken there.

In a browser a tooltip fades out for 120 ms once nothing hovers it, and stands over the zone until it has: an item taken
straight up past its own was refused there. So the stylesheet puts every tooltip away, at once, while the document is marked
as carrying. Flutter puts them all away at the press.

### 6. The scroll view near whose edge the pointer is

It was the one around the holder the item is offered to, and a header over that edge now keeps the item from the holder, so
the view would stop scrolling back. So with no landing it is the one around the holder that may take the item where the pointer
is, whatever covers it there in the layer the person sees: a week under a header the page draws over it, or a board's column
under a round button. One behind a dialog is not asked. Where no such holder lies there, it is the topmost view under the
pointer that scrolls one, so notes beside a board stay where they are. Then it is the item's own, which goes on past its edge
as before, and which a page around it does not take the place of: the page is near its own edge wherever the list's foot is, and
at its end it would move nothing. Rejected: the view around the topmost thing seen, which finds a header pinned inside the view
and not one drawn beside it; and leaving out every view the item's own is in, which held the page still under its header for an
item taken from a tray that scrolls in it.

What may take the item is read once, as it is picked up. An app that moves the item while it is carried may draw a sentence where
its list stood, and a browser's render keeps the element and takes the list's group off it: asked again at every move, the group
was gone and nothing took the item.

### 7. What takes an item takes the pointer while one is carried

In a browser a column or a box that paints nothing disclaims the pointer (#2283), so a press beside what it holds reaches the
page behind it, and `elementsFromPoint` leaves it out: a board's column took a card over another card and not under the last
one, nor with none in it. The document says it is carrying (`data-eq-carrying`) from the pick up to the release, and the
theme's stylesheet gives the zones and the lists the pointer while it does, so the browser's own order still says which is in
front. The carry holds the pointer then, so nothing else hears it. Rejected: the zones' boxes compared with the point, which is
what let an item through a dialog, and `auto` on every zone, which would take the press of what is behind an empty one.

## Risks / Trade-offs

- [An app that paints its sign over the zone from outside it] → the sign covers the zone. Upgrading says to paint it
  inside, as the wiki's example does.
- [Words or a drawing with nothing painted around them, drawn over a zone, cover it on Photon and not in a browser, where they
  disclaim the pointer] → the listeners' hit test has the same two answers. It is #2871.
- [In a browser the layer a `Stack` puts around an empty box takes a dropped file, so a target under it hears nothing] →
  it is #2865, a press meets it too, and the browser test names it.
- [A frame with a holder records every node after it] → the same record a listener starts, one entry a node.
