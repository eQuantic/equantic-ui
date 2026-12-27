## 1. The finger

- [x] 1.1 `PhotonHost.Arm` arms one scroll view on each axis, the second around the first, and beside a drag surface the one on the other axis.
- [x] 1.2 `PhotonHost.PointerMove` gives the finger to the one it has gone further along, once.
- [x] 1.3 `NestedScrollViewsTests`: a strip in a page, a list in a board, a row that swipes in a list, a strip in a surface that is dragged down, a slanted drag, a drag that turns, a tap, a flick, a sheet, a mouse, a pen, and a strip and a row in a dialog.
- [x] 1.4 `TableViewportTests`: a table in a row that swipes, and a drag surface in a cell of a table in a page.

## 2. The keyboard

- [x] 2.1 `NestedScrollViewsTests`: Tab and Shift+Tab to a control in a strip in a page, and to one that two vertical views hide.

## 3. Proof

- [x] 3.1 On this Mac: over `main`'s host 10 of the 20 cases fail, and the two of the keyboard pass, since #2782 did that half.
- [x] 3.2 Eleven wrong fixes each fail at least one: the inner view first, an axis chosen again on every move, the page behind a dialog under a strip, the same under a row, a scroll view armed on the drag surface's own axis, the drag surface first, no scroll view beside a drag surface, one for a mouse too, one for a finger alone, one around a table that let go of the press, and the focus that moves the innermost view alone.

## 4. What says it

- [x] 4.1 The ledger's entry.
- [x] 4.2 equantic.tech searched for what this changes.
