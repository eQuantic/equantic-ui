## 1. The wheel

- [x] 1.1 `PhotonHost.ScrollBy` asks whether something that scrolls vertically stands around a horizontal view or inside it.
- [x] 1.2 `VerticalWheelTests`: the code editor, a strip in a page and in one that fits, a trackpad, a column in a board, a table, Shift, a dialog.
- [x] 1.3 Proof, on this Mac: 4 of the 9 cases fail without the change. Six wrong fixes fail as well: one that counts what stands in another layer, one that looks only around the strip, one that counts what fits, one that forgets Shift, one that forgets tables, and one that hands the strip what the page leaves.

## 2. What says it

- [x] 2.1 The ledger's entry.
- [x] 2.2 equantic.tech searched for what this changes.
