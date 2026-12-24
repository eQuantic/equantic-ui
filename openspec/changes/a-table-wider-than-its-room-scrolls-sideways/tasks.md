# Tasks

## 1. A flexible track with a minimum

- [x] 1.1 `GridTrack.Flex(weight, min)` in the vocabulary and its twin, a negative or not finite minimum refused in both, and the public API declared. Verify: the refusals are tested in C# and in the runtime
- [x] 1.2 Both web lowerings write `minmax(<min>, Nfr)`. Verify: one template from either, and `minmax(0, Nfr)` unchanged with no minimum
- [x] 1.3 Photon's grid gives a column under its minimum the minimum and shares the rest again. Verify: the spec's widths in `S4GridLayoutTests`, the same grid measured in a browser, and the test fails with the minimum applied after the sharing instead of within it

## 2. The table

- [x] 2.1 `DataTable` gives each flexible column its `MinWidth`, sums its least width and stands in the scroll view of the design's D2 and D3. Verify: the payments table at 314, 424, 600, 624 and 980 on both targets, each narrow width failing before the change
- [x] 2.2 A heading stands over its column at every offset, and a table that fits scrolls nothing and is as tall as its rows in a taller and in a shorter column. Verify: on both targets, and with the box of D3 taken out the browser's test fails
- [x] 2.3 The records the table's tree moves are written again and read: the twin, the parity fixture, the runtime's budget. Verify: no other component's record moved

## 3. The keyboard, the pointer and the page around

- [x] 3.1 The keyboard's focus on a control in the last column, on a resize handle and back on the first heading brings each into view. Verify: on both targets, failing before the change
- [ ] 3.2 A finger, a wheel and the focus over a table that scrolls sideways inside a page that scrolls down move what the design's table says. Verify: on Photon, once the three bugs it names are fixed, and in a browser

## 4. Cost

- [x] 4.1 A table of 200 rows is measured on Photon before and after, and the number is written in the design with what it decided

## 5. The sample, the documentation and the records

- [ ] 5.1 The dashboard's customer column states its least width, and the README's picture of that screen is held against the page. Verify: the page in a browser at the five windows, and the page in the picture's window, 1440 by 900, drawn the same before and after
- [x] 5.2 The wiki's Lists and Data and the page on grids in five languages, `Upgrading` in its two, `docs/FLUTTER-PARITY.md`, the ledger entry, and the company site searched for what this changes
