# Design

## Prior art

- **Flutter** has no such moment. `RenderAbstractLayoutBuilder` reads its own constraints, builds the child and lays it out, once, inside
  the layout of what is around it, and a viewport tells its `ScrollPosition` how far it scrolls (`applyContentDimensions`) after what it
  holds is laid out, so an offset only ever meets the final extent. `computeDryLayout` refuses to run a builder for a speculative
  measure. Photon does the same here.
- **.NET MAUI** hands a layout its constraints in `CrossPlatformMeasure`, and has no builder over them.
- **Blazor** has no builder either. Its `Virtualize` meets the browser's own hand on the offset: it turns `overflow-anchor` off where the
  browser would compensate what the component already does, and adjusts `scrollTop` itself elsewhere.

In a browser a room can only be read by laying the page out, and the page is the one on screen. So this change keeps what Flutter gets
from its order: the offset never meets an extent that is not the final one.

## What was measured

A box of 332.4 px with 892 px after it, in a view of 644 px at its end, measured as the runtime measures it. Chromium 145, Firefox 146 and
WebKit (macOS 27.3).

| | Chromium | Firefox | WebKit |
|---|---|---|---|
| measured as it was | 680 to 348 | 680 to 348 | 680 to 348 |
| the offset given back after | 680, no event | 680, one scroll event | 680, no event |
| held while measured | 680, no event | 680, no event | 680, no event |
| the page itself at its end, as it was | stays | stays | 624 to 292 |
| the page itself at 300, the box in sight, as it was | 300 to 292 | 300 to 292 | 300 to 292 |
| the page itself, held | stays | stays | stays |

That page is a bare one. In the browser suite's, a whole form, the page at its end moves in Firefox too when nothing holds it, and a press
after typing moves it in all three. There an offset given back is reported by Firefox and WebKit in every view, and by Chromium in the one read
from the right.

What an emptied box holds still shows past it and still counts as something to scroll over, which is why a view that holds a builder
alone never jumped: what moves is what stands after the box.

The hold costs one more layout in a pass that measures. Over 3,000 rows in Chromium a measure takes 1.5 ms, 2.0 ms where nothing is
scrolled and the scrollers are only asked where they stand, and 2.0 to 2.6 ms where one is held.

## Decisions

**D1. Held, not given back.** Giving the offset back is less code and ends in the same place. It is also a scroll, which a browser reports,
so a view whose `onScrolled` builds the page would measure and scroll again at every build, and a glide on its way would end there.

**D2. An element out of the flow, in the scroller.** It takes no room from anything, so the room that is read is the one the box has. A
margin or a minimum size on what the scroller holds would hold the place too, and would be read as room by what grows in it. It has an
area of one pixel: with none, Chromium and Firefox leave it out of what they scroll over. It stands on the axes the scroller is away on,
since a view that only scrolls down must not be given something to scroll to sideways. Where the offset counts from the far end, in a
view that reads from the right, it stands at that end.

**D3. Placed by the scroller itself.** What is out of the flow belongs to the nearest positioned box, so a scroller with no position takes
`relative` for the time of the measure. The page is left as it is: what belongs to no box is what it scrolls over, and a position on the
root would move what is placed against the window.

**D4. The scrollers are asked, not remembered.** `kept-scroll.ts` knows what was scrolled by its events, and an event comes a frame later. A
field the keyboard reaches scrolls into view and builds its form before that.

**D5. The box is still measured emptied.** Two intrinsic sizes no smaller than what the box has would never shorten the page, and would
read another room: a box stretched to a line of 200 px that holds 300 is told 200, and would be told it has no limit.

## What stays

Where a scrollbar takes room, and a view overflows only by the height of the box, the emptied view loses its scrollbar, and the room read
is wider by it. That is read today at any offset, and now only at the start: away from it the scroller keeps its bar and the builder is told
the room it has. A view that overflows without the box, and one that holds the box alone, read the same room at any offset.

In the page's own scroll Firefox and WebKit still fire one scroll event for a measure of a box above the window, with the offset where it
was: their scroll anchoring follows the lines on screen there and back. A `ScrollView` has anchoring off.
