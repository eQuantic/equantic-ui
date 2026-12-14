## 1. A table's cell is its content (catalog-customization)

- [x] 1.1 Write the failing tests first, against the old shape: in `tests/eQuantic.UI.Native.Engine.Tests/TableBuildersTests.cs`,
  that a builder's cell and heading are the grid's items on the web (the lowered row grid's children are the text's
  `span`s, `eq-type-bodym` cut to one line, the header's `eq-type-label`) and on Photon (no `Box` between a `Grid` and
  the builder's `Text` in the `LayoutNode` tree, the text measured in `BodyM`/`Label` on one line, the heading drawn in
  the heading's colour, `InkOf`), and that a long single-line cell laid out on Photon is as wide as its column and
  every row's cells start at the header's x. Show each fails on `main` for the right reason (the box is there); the
  Photon geometry test passes on `main` already, and says so in its summary: it is the reference the web must meet.
- [x] 1.2 In `src/eQuantic.UI.Components/Table.cs`, state `Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 1 }`
  on each row's `Box` and `Foreground = headerColor`, `Content = new ContentStyle { Role = TypeRole.Label, MaxLines = 1 }`
  on the header's `Box`; add a builder's node to the grid as it is. Leave the strings' path as it is. Update the XML
  documentation of `HeaderBuilder`, `CellBuilder` and the class (the look is the row's and the header's).
- [x] 1.3 Regenerate the twin `src/eQuantic.UI.Runtime/src/shared/components/Table.ts` with `EQ_UPDATE_TRANSPILED=1` on
  `SharedComponentTranspilationTests`, and the parity fixture with `EQ_UPDATE_PARITY_FIXTURE=1` on
  `ComponentParityFixtureTests` (`table-with-builders` loses the cell's and the heading's `div`); read both diffs, then
  run the runtime's suite (`dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`), whose spec replays the fixture
  through the browser's lowering. If the served runtime's budget moves, record it with `EQ_UPDATE_RUNTIME_BUDGET=1` and
  say by how much.
- [x] 1.4 Prove 1.2 against the most plausible wrong fix: the look stated on the row's `Grid`'s parent `Column` instead
  of the row's box (it reaches the header too, so the heading test fails), and the wrapper kept for a non-`Text`
  content (the icon cell of 1.1 fails). Run `TableBuildersTests`, `Wave3GoldenTests` (the table's Photon pixels, which
  must not move: no builder there), `ListsAndTablesStyleRealizerTests`, `ListsAndTablesStyleTests`, `ThemeSlotsTests`
  and `NavigationAndCollectionSlots*Tests`.
- [ ] 1.5 Check against the real thing: build the benchmark's app and open `/grid` in Chromium (the harness's browser
  or a Playwright script): every body cell's left edge equals its heading's in all 1,000 rows, a cell whose text is
  wider than its column ends in an ellipsis inside it, and the row with the open quantity editor keeps the checkbox's
  visible box where it was (decision 2's risk; if it stretched, stop and raise it on the issue). Record the measurement
  in the pull request.

## 2. Measure /grid

- [ ] 2.1 With the benchmark harness, measure the `/grid` document's bytes before and after group 1, cold, and the
  first working click under the weak 4G profile. The expected saving is at least 25 bytes for each of 6,000 cells,
  about 146 KB of the 1,503.5 KB document. That figure is an estimate until this measurement replaces it.
- [x] 2.2 Run `DocumentBudgetTests` and confirm it moves no route: no dashboard page uses `Table`.

## 3. Document and archive

- [ ] 3.1 Update the wiki's page that documents `Table` and its builders, in every language it is written in, under
  the version mark of the release it ships in. It says that the look is the row's and the header's, and that a long
  cell ends in an ellipsis. Add the proposal's migration line to the Upgrading page, in every language. Write one
  ledger entry as a file under `docs/ledger/`, citing #2293, with the figures task 2.1 measured.
- [ ] 3.2 File the follow-up named by decision 2 under the parity epic: lower a flex grid track as `minmax(0, Nfr)`, and
  stop stretching its items.
- [ ] 3.3 Run `./scripts/check-openspec.sh`, then archive before the merge with
  `./scripts/openspec.sh archive a-table-cell-is-its-content --yes`.
