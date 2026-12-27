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
  the runtime makes is noted at once, because its event comes a frame later.
- **The offsets are read once before the first element moves and written once after the last.** Interleaved with the moves,
  each read would lay out what the move before it dirtied.
- **What is kept is the browser's own number**, `scrollLeft` and `scrollTop`, negative where the page reads right to left:
  the element is the same before and after, and so is its direction.
- **The parent of what moves is left out.** It does not move, and where it stands is the browser's own business as its
  content changes order.
- **Both ways of moving are covered by the same code**, `moveBefore` included: Firefox has it and forgets. A write that finds
  the offset already there is not made, so Chromium pays the reads alone, and only for a list something in was scrolled.

It is asked in the three places that put an element of the page somewhere else in it: the keyed reorder, a heading written
at another level, and the layer that leaves. The write is `scrollTo` with `behavior: 'instant'`, since an app's own CSS can
say `scroll-behavior: smooth`, and the view would glide back from its start.

## What a view is owed

`ScrollViewportState` keeps the offset it was asked for while two things hold: the browser stopped the view short of it, and
a surface inside the view is still to be drawn. Each surface answers the second itself (`Surface.owes`): a builder that has
not run, a custom layout whose delegate has not. A page that loads neither module asks the document nothing.

It is asked for again after the surfaces of every pass settle, which covers a builder inside a builder with no count of how
many passes that takes. It ends when the view stands where it was asked to, when nothing in it is left to draw, or when the
view is somewhere the runtime did not leave it, which only a reader does. Another `Request` replaces it.

The alternative was to run the builder's build before the scroll view is committed. It cannot be done in the same pass: the
room is only known once the box is in the document, and the build it asks for is the component's above it, which may hold
the scroll view itself.

## What it does not change

A view asked past the end of content that is all there stands at that end, and stays there when more arrives: it is the
rule the `scrolling` capability already states, and content an app loads later is not content still to be drawn.
