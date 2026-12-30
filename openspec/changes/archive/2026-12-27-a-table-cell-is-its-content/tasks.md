## 1. A table's cell is its content (catalog-customization)

- [x] 1.1 Write the failing tests first, against the old shape: in `tests/eQuantic.UI.Native.Engine.Tests/TableBuildersTests.cs`,
  that a builder's text, in a cell and in a heading, is the grid's item on the web (the lowered row grid's children are the text's
  `span`s, `eq-type-bodym` cut to one line, the header's `eq-type-label`) and on Photon (no `Box` between a `Grid` and
  the builder's `Text` in the `LayoutNode` tree, the text measured in `BodyM`/`Label` on one line, the heading drawn in
  the heading's colour, `InkOf`), and that a long single-line cell laid out on Photon is as wide as its column and
  every row's cells start at the header's x. Show each fails on `main` for the right reason (the box is there); the
  Photon geometry test passes on `main` already, and says so in its summary: it is the reference the web must meet.
- [x] 1.2 In `src/eQuantic.UI.Components/Table.cs`, state `Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 1 }`
  on each row's `Box` and `Foreground = headerColor`, `Content = new ContentStyle { Role = TypeRole.Label, MaxLines = 1 }`
  on the header's `Box`; add a builder's text to the grid as it is, and anything else in a box that states nothing, a text cut to several lines or filled with a gradient included. Leave the strings' path as it is. Update the XML
  documentation of `HeaderBuilder`, `CellBuilder` and the class (the look is the row's and the header's).
- [x] 1.3 Regenerate the twin `src/eQuantic.UI.Runtime/src/shared/components/Table.ts` with `EQ_UPDATE_TRANSPILED=1` on
  `SharedComponentTranspilationTests`, and the parity fixture with `EQ_UPDATE_PARITY_FIXTURE=1` on
  `ComponentParityFixtureTests` (`table-with-builders` loses the cell's and the heading's `div`); read both diffs, then
  run the runtime's suite (`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`), whose spec replays the fixture
  through the browser's lowering. If the served runtime's budget moves, record it with `EQ_UPDATE_RUNTIME_BUDGET=1` and
  say by how much.
- [x] 1.4 Prove 1.2 against the most plausible wrong fix: the look stated on the row's `Grid`'s parent `Column` instead
  of the row's box (it reaches the header too, so the heading test fails), and the box taken from every content (a
  checkbox is pressed across its column and moves in a row an editor made tall:
  `tests/e2e/tests/table-controls.spec.ts` fails). Run `TableBuildersTests`, `Wave3GoldenTests` (the table's Photon pixels, which
  must not move: no builder there), `ListsAndTablesStyleRealizerTests`, `ListsAndTablesStyleTests`, `ThemeSlotsTests`
  and `NavigationAndCollectionSlots*Tests`.
- [x] 1.5 Check against the real thing: publish the benchmark's app with this `Table` and with `main`'s, and open `/grid`
  in Chromium. Every body cell's left edge equals its heading's in all 1,000 rows, a cell whose text is wider than its
  column ends in an ellipsis inside it, and the row with the open quantity editor draws the checkbox where it was
  (design, Risks). The two builds have to agree on each. Record the measurement in the pull request.

## 2. Measure /grid

- [x] 2.1 With the benchmark harness, measure the `/grid` document's bytes before and after group 1, cold, and the
  first working click under the weak 4G profile. Measured: 1,301,503 to 1,197,370 bytes,
  54,433 to 53,485 with brotli, 18,077 to 14,074 elements, and the first working click 192 ms sooner in the median of nine
  pairs.
- [x] 2.2 Run `DocumentBudgetTests` and confirm it moves no route: no dashboard page uses `Table`.

## 3. Document and archive

- [x] 3.1 The ledger entry, with the figures 2.1 measured. The wiki's Fields and Styles says what the builders are handed and that a
  content with no colour takes the heading's, which both stay true, so no page of it changes.
- [x] 3.2 Run `./scripts/check-openspec.sh`, then archive before the merge with
  `./scripts/openspec.sh archive a-table-cell-is-its-content --yes`.
