## 1. Measure (#2161)

- [x] 1.1 The web's floating header, measured in Chrome: where it stands, scrolled or not, and where the rows after it stand

## 2. Lay it out against the window

- [x] 2.1 A floating `Pinned` measures its child against the window and is empty in its parent's flow
- [x] 2.2 A line, single or wrapping, gives it no room and no gap, written there or built by a component there
- [x] 2.3 The layout engine places it at its offset from the window's top, and the scroll view's pinning pass leaves it

## 3. Draw it over the page

- [x] 3.1 What it draws, the presses it takes and what counts as on screen are not clipped by what it is written in

## 4. Proof, documentation and the suites

- [x] 4.1 `AFloatingPinnedTakesNoRoomTests`, failing without the fix
- [x] 4.2 `Pinned`'s doc, and a ledger entry under `docs/ledger/`
- [x] 4.3 Every test project of the solution with the Conformance suite in full, each read by its exit code
