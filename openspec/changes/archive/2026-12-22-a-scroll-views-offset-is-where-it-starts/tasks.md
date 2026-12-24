# Tasks

- [x] 1.1 `ScrollRequestTests`: a view built again with another offset stays where it stands, and one opened past its
      content stays at the end when more arrives.
- [x] 1.2 `node-states.spec.ts`: the same two on the web.
- [x] 1.3 The paint walk writes the offset on the view's position, off the node the frame keeps, and
      `ScrollRegion.Fallback` and the `fallback` of `ScrollClock.ScrollBy` go.
- [x] 1.4 `HeaderScrolledNativeTests`, `PinnedScrolledNativeTests` and `ACollapsedLookOnPhotonTests` ask with `Request`.
- [x] 1.5 The wrong versions fail the new tests: Photon as it was, a view opened at 0 whose offset is never written, and an
      offset past the end kept as asked.
- [x] 1.6 `declareScrollViewport` takes every scroll view, and one drawn at 0 that asks for nothing is known from its first
      pass: `scroll-viewport.spec.ts` builds it again with an offset, scrolled and not.
- [x] 1.7 What the second review found: a view measured in two rooms (`ScrollRequestTests`), a view that turns with a
      request it honoured, on both targets, an element another view scrolled and one that replaces the view's own
      (`node-states.spec.ts`).
- [x] 1.8 The ledger entry and the Upgrading entry.
- [x] 1.9 The suites.
