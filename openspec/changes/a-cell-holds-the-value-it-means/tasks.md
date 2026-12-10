# Tasks

## 1. The value and its reading

- [x] 1.1 Measure in .NET (`dotnet fsi`) every input of the conformance table in `en-US`, `pt-BR`, `de-DE` and
      `fr-FR`: `double.TryParse` with groups and exponent, the `N0` round trip, `DateTime.TryParse`, and record the
      cases where .NET and Excel disagree
- [x] 1.2 `SheetValue`, `SheetValueKind`, `SheetError` and `SheetValueReader` in the engine, reading errors, the given
      boolean words, numbers with Excel's grouping by the `N0` round trip and a percent, dates and times, and text;
      the `PublicAPI` lines; verify engine tests for the spec's "Numbers in English", "Numbers in Portuguese" and
      "Dates, booleans and errors"
- [x] 1.3 A conformance table executing the reader on both sides per culture, the transpiled twin regenerated;
      verify the spec's "The same reading on both targets"

## 2. The document holds values, and a calculator plugs in

- [x] 2.1 `SheetDocument` keeps the value beside the input, read by `SetCell` and set by `SetValue`; `GetValue`; the
      history's snapshots carry both; verify that an undo restores the value read, after the culture changed
- [x] 2.2 `ISheetCalculator` and `SheetController.Calculator`: claimed inputs evaluated when written, dependents
      re-evaluated in the calculator's order; verify the spec's "No calculator" and "A calculator that multiplies"
      with a test calculator
- [x] 2.3 The summary counts numbers and dates by value; the status bar requirement's scenarios, the new "A number
      with a thousands separator" included, on Photon and in the runtime

## 3. A cell shows its value's kind

- [x] 3.1 `SheetController.SpillRun`; `Spreadsheet` draws each cell aligned by kind, the table under the cells holding
      their background, spilling text unclipped over its run with the gridlines it crosses left out, and `###` for a
      number or a date too wide; `SdkStrings` gains the boolean words in each culture and the component hands them
      to the engine; verify Photon and runtime tests for "Alignment by kind", "Text spills over empty neighbours" and
      "A number too wide for its column", A/B against the component before it
- [x] 3.2 The parity fixture's spreadsheet cases and the variant matrix's pins regenerated and reviewed; the spreadsheet
      bench holds its ceilings
- [ ] 3.3 Check against the real thing: the dashboard's sheet in Chromium and PhotonDesktop's sheet, numbers on the
      right, long text running over empty cells, `###` in a narrow column, and the cells read one by one

## 4. Fill series

- [ ] 4.1 The series of `Fill`, the modifier switching series and copy, and a fill back counting back; verify engine
      tests for "Two numbers", "One number, and the copy switched" and "Names and dates" in `en-US` and `pt-BR`,
      against the sequences Excel produces
- [ ] 4.2 The fill handle dragged back into the selection shades and clears; the double-click on the handle fills to
      the neighbour's data; verify engine and host tests for "Dragged back two rows" and "A column of names beside it"
      on both targets
- [ ] 4.3 Check against the real thing: in the dashboard and PhotonDesktop, a series dragged, a copy with Ctrl (⌥),
      a double-click on the handle and a drag back

## 5. AutoComplete

- [ ] 5.1 AutoComplete in the entry; verify engine tests for "One name in the column" and "Two names that start
      alike", Backspace and Tab, and the same keys through the web's text door and Photon's host
- [ ] 5.2 Check against the real thing: typing in a column of names in Chromium and PhotonDesktop, an input method's
      composition included

## 6. Documentation and integration

- [ ] 6.1 The wiki's Components page (the spreadsheet: values, display, fill and AutoComplete) in its five languages,
      on a wiki branch named like this pull request's; `docs/SPREADSHEET-PLAN.md` (slice 5 delivered, D7, D8 and the
      fill half of D16 closed); a ledger entry under `docs/ledger/` citing #987
- [ ] 6.2 The full local suites, one at a time under the locks: the runtime, every test project and Conformance; the
      four samples build; OpenSpec validates strictly
- [ ] 6.3 Archive the change (`openspec archive a-cell-holds-the-value-it-means --yes`) before the pull request merges,
      and verify `openspec/specs` reads the new requirements
