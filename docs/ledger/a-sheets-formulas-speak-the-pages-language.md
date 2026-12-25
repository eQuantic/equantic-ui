- **2026-12-22 · A sheet's formulas speak the page's language, with 113 functions.** Slice 7 of the spreadsheet plan
  closes with its fourth pull request. The catalogue goes from 42 functions to 113, with the conditional sums, the
  statistics, the texts, the dates, the lookups and the references, and each built-in is typed and shown under its name in
  the page's language: `=SOMA(1,5;2)` in `pt-BR` is stored as `=SUM(1.5,2)`. To hold them, a function answers a reference
  as well as a value and reads an argument only when it needs it, a step computes each cell as it orders it so that a
  computed reference can wait for its cells, a date holds Excel's serial with its 1900 calendar and is typed
  in the shapes Excel reads, only what a formula reads makes a cycle, and the sheet's clock is
  the document's. 3 459 of the fixture's 3 473 formulas agree with the workbook Excel for the web saved and 14 are listed
  with their reason. `ISheetCalculator` has one method, `Recalculate`, in place of `Dependents` and `Evaluate`
  ([#2211](https://github.com/eQuantic/equantic-ui/issues/2211),
  [#2212](https://github.com/eQuantic/equantic-ui/issues/2212),
  [#2213](https://github.com/eQuantic/equantic-ui/issues/2213), of
  [#989](https://github.com/eQuantic/equantic-ui/issues/989)).
