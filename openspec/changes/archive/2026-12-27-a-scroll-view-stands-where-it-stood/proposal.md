# A scroll view stands where it stood, and where it is asked to

## Why

Closes #2853 and #2854, two bugs of a scroll view in the browser, under "The transpiler's fences hold on every path".

A list that reorders its items moves their elements, and the browser forgets how far each scroller in them was scrolled
(#2853). Measured on `main` at `28099bf9f`:

| Browser | What the runtime moves an element with | A scroll view in what moved |
|---|---|---|
| Chromium | `moveBefore` | stands where it stood |
| Firefox | `moveBefore` | stands at its start |
| WebKit, which has no `moveBefore` | `insertBefore` | stands at its start |

A `ListView` that moved is blank: it holds the rows of the offset it had, and no scroll event says it lost it. Safari was
not run when the issue was filed, and every reorder there loses the place of every scroller in what it moves. A dialog that
closes loses it too, in every browser, because it fades out under the page's body: one scrolled to its foot jumps to its
top as it leaves.

A scroll view over what a `LayoutBuilder` builds opens at its start, whatever its `Offset` or its first `Request` says
(#2854), in the three browsers. The builder builds a pass after the one that wrote its box, for the room the browser gave
it, and by then the view had been scrolled as far as an empty box goes.

## What Changes

- What a reorder moves, and a layer that leaves, keep every scroller in them where it stood, on both axes, whether the
  page reads left to right or right to left. A scroller is anything the page scrolled: a `ScrollView`, a `ListView`, a
  table's window, a field of many lines or an element of the app's own.
- A scroll view asked to stand past what it holds so far is asked again until what it holds is all there: a
  `LayoutBuilder` inside it built, one inside that one too, and a custom layout ran its delegate. A reader who scrolls it
  meanwhile is left where they went. One asked past the end of content that is all there stands at that end, as today.

Nothing an app writes changes. The change is in the runtime alone: `dom/kept-scroll.ts` is new, and the reconciler, the
scroll viewports and the two surfaces that finish after the write use it. Photon keeps a view's offset in its position and
lays a builder out inside the scroll view's own layout, so it does both already. No public surface and no developer
surface moves.

It follows `docs/PRINCIPLES.md`'s rule that both targets answer alike, and it bends none.
