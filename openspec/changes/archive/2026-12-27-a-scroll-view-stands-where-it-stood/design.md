# Design

## Prior art

**Flutter** has neither problem, by its shape. A `ScrollPosition` holds the offset in Dart, beside the widget's element
(`scroll_position.dart`), and an element that a keyed list reorders keeps its state, so there is nothing for the platform to
forget. A `LayoutBuilder` builds inside the layout of the viewport that holds it, so `applyContentDimensions` is told the
whole extent before the first paint, and only an offset past that extent is corrected. Photon is built the same way. The
web is not: the browser holds the offset, and lays out after the runtime wrote.

**Blazor** reorders with `insertBefore` between two markers (`LogicalElements.ts`, `permuteLogicalChildren`) and gives
back neither the focus nor the scroll. A list that must keep them is the app's to handle in JavaScript.

**.NET MAUI** has the second problem on Windows and answers it with a pending request: `MapRequestScrollTo`
(`ScrollViewHandler.Windows.cs`) keeps a scroll asked for while the content was not measured, the last one winning, and
carries it out when the content panel has a size. That is the idea taken here. It waits for any size at all, so content that
grows in two steps would still stop it short. Here the view waits until nothing in it is still to be drawn, and says so
from what the runtime knows, never from a size.

## What a move forgets

- **The scrollers are known by their scroll events.** One listener on the document, captured since a scroll event does not
  bubble, notes each element that was scrolled. The other way is to look for scrollers in what is about to move, which
  reads an offset of every element in it, or a computed style, and lays the page out for a list nobody scrolled. A scroll
  the runtime makes is noted at once, because its event comes a frame later. What a reader scrolled of the server's page
  before the runtime listened is looked for once, as it starts to.
- **The offsets are read before the first write of a pass and given back after the last.** Reading an offset lays the page
  out as it is at that moment. In the middle of a write the items that leave are gone and the ones that come are not there
  yet, so the browser cuts every scroller around the list to what it holds then, for good: a page at 1500 went to its start
  in Chromium and Firefox when its list replaced most of its items. The page is written whole in one turn, so the first
  patch reads, the rest find it read, and what is given back is asked once, first of what follows the write: before the
  focus, which may scroll to its control, and before a scroll view goes where the pass asks it to.
- **What is kept is the browser's own number**, `scrollLeft` and `scrollTop`, negative where the page reads right to left:
  the element is the same before and after, and so is its direction.
- **Nothing is given back in a page nothing moved in.** Content that shrank under a scroller cut it, and that is where it
  stands.
- **Only what was forgotten is given back**: a scroller that stood somewhere before the write and is at its start after it.
  One that stands anywhere else was put there by the browser for a reason of its own. A scroller in an arm that is not shown
  has no box and says 0, and stands where it stood as soon as it has one, and a scroller of the app's own is kept on the lines
  a reader looks at when others come above them. Any difference from the offset read before was taken for a loss at first,
  and undid both when anything else in the page moved.
- **Both ways of moving are covered by the same code**, `moveBefore` included: Firefox has it and forgets. In Chromium, which
  does not, nothing is written, and a page pays the read of each scroller that was scrolled.

It is asked in the three places that put an element of the page somewhere else in it: the keyed reorder, a heading written
at another level, and the layer that leaves. The write is `scrollTo` with `behavior: 'instant'`, since an app's own CSS can
say `scroll-behavior: smooth`, and the view would glide back from its start.

## What a view is owed

`ScrollViewportState` keeps the offset it was asked for while two things hold: the browser stopped the view short of it, and
a surface inside the view is still to be drawn. Each surface answers the second itself (`Surface.owes`): a builder whose box
is still to be measured, or was built for another room, and a custom layout whose delegate is still to run for the pass that
lowered it. Its first pass is not special: one that grows in the pass that asks for its new end has the size of the pass
before until then. A page that loads neither module asks the document nothing.

It is asked for again after the surfaces of every pass settle, which covers a builder inside a builder with no count of how
many passes that takes. It ends when the view stands where it was asked to, when nothing in it is left to draw, or when the
view is somewhere the runtime did not leave it, which only a reader does. Another `Request` replaces it.

The alternative was to run the builder's build before the scroll view is committed. It cannot be done in the same pass: the
room is only known once the box is in the document, and the build it asks for is the component's above it, which may hold
the scroll view itself.

## What it does not change

A view asked past the end of content that is all there stands at that end, and stays there when more arrives: it is the
rule the `scrolling` capability already states, and content an app loads later is not content still to be drawn.
