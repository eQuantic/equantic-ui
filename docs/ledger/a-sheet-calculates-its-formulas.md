- **2026-12-11 · A sheet calculates its formulas, in a package an app opts into**: the first pull request of slice 7 of
  the spreadsheet's plan, a sub-issue of the epic #981
  ([#989](https://github.com/eQuantic/equantic-ui/issues/989)), closing 7a
  ([#2207](https://github.com/eQuantic/equantic-ui/issues/2207)) and 7b
  ([#2208](https://github.com/eQuantic/equantic-ui/issues/2208)). A package that packs its sources with an
  `EqSourceLibrary.marker` is compiled by each app's build as a referenced project is, and eqc decides what the
  runtime provides by a type's assembly, not by its namespace, so `eQuantic.UI.Sheet.Formulas` reaches the browser
  while `runtime.js` stays byte for byte the same. An app opts in with the package reference and
  `new SheetController(calculator: new FormulaCalculator())`. The engine reads Excel's grammar and precedence
  (`=-2^2` is 4), computes the first tier of 42 functions, recalculates only what follows a change, once per step and
  with no recursion, holds a circular reference at 0 and names it in the status bar. A formula is stored in Excel's
  form and shown in the culture's (`=SUM(1,5;2)` in pt-BR). An app adds its own function in C#. A chain of 100 000
  cells recalculates in 62 ms in .NET and 215 ms in the browser, against budgets of 100 and 400. `ISheetCalculator`
  widens and its old members go (`Bind`, `Evaluate(cell, document)`, `Dependents` over a set, `Circular`, `Store`,
  `Display`, `Holder`; `Shift`, `Relocate`, `Move` and `Assist` are declared for the slices after this one), and
  `SheetController` takes the calculator. Excel's own answers for the fixture wait for the saved workbook. Fixed in
  the same change: four edge cases of the typed values
  ([#2214](https://github.com/eQuantic/equantic-ui/issues/2214)), a bare type as a switch statement's case that was
  compiled to an equality, silently ([#2222](https://github.com/eQuantic/equantic-ui/issues/2222)), and
  `string.CompareOrdinal`'s five-argument overload, which the build refused
  ([#2223](https://github.com/eQuantic/equantic-ui/issues/2223)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet-formulas`).
