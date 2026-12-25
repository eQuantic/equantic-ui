# Tasks

## 1. The cell

- [x] 1.1 `DataTable.Cell` cuts at its box and puts the inset on the row inside it, and the selection column's cells are not cut. Verify: `ATablesCellIsCutAtItsColumnTests` and `table-cells.spec.ts` fail without the cut, and with the inset on the box that cuts
- [x] 1.2 The records the cell's tree moves are written again and read: the twin, the parity fixture, the variant matrix and the runtime's budget. Verify: no other component's cell moved

## 2. The panel

- [x] 2.1 `dom/anchor-inset.ts` takes a panel a box would cut out of it, stands it above its anchor or brings it up when the window ends, follows its anchor and its own size in every frame, and puts it back. Verify: `anchor-inset.spec.ts`, and `table-cells.spec.ts` with a list, a menu and a tooltip in a cell fails with the cut alone
- [x] 2.2 `dom/cut-boxes.ts` puts a box the browser scrolled for the keyboard, or for a selection, back at its start. Verify: `cut-boxes.spec.ts`, and `table-cells.spec.ts` with three buttons in a cell with room for one
- [x] 2.3 `Anchored` says what cuts a panel and what does not. Verify: read
- [x] 2.4 A panel is placed by where it rests, as the styles show it, and a table view scrolls it: a motion, two tooltips at once, a tooltip's distance, a list's scroll and a panel that grows. Verify: `anchor-inset.spec.ts` and `table-cells.spec.ts` fail on the code the review read
- [x] 2.5 A tooltip is placed under Reduce Motion and when a render changes it, a list goes with a field its scroller gets too short to show, and a panel in a table view is placed after the view moved its cells, in every frame of a glide. Verify: `anchor-inset.spec.ts` and `table-cells.spec.ts` fail on the code the second review read

## 3. Proof

- [x] 3.1 The payments table is measured at the five widths of the issue, on Photon, and in a browser as the server wrote it and hydrated. Verify: each narrow width fails before the change
- [x] 3.2 The ledger entry under `docs/ledger/`, citing #2681, and the wiki's pages in five languages
