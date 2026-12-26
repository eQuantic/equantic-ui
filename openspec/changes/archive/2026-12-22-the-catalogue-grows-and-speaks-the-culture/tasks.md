# Tasks

PR 4 of #989's four pull requests (design decision 9 of `a-sheet-calculates-its-formulas`), closing 7e (#2211), 7f
(#2212) and 7g (#2213). It lands after PR 1, in any order with PR 2 and PR 3, and ends with the archive of this change.

The work is split between two engineers, **A** and **B**: two groups that run at the same time share no file.

## 1. The fixture and the names (first, alone)

- [x] 1.1 The rows of tiers 2 to 4 in `formulas.fixture.tsv`, those the design asks Excel for included, the source
      workbook written (`FormulaFixtureSourceTests`), and handed to Edgar for Excel for the web. The saved file is committed with the
      group that makes its rows pass, never with a line of differences per function not written yet
- [x] 1.2 `FormulaNames.resx`, `.pt-BR`, `.es`, `.fr`, `.de` and `FormulaNames.Designer.cs` at the package's root, from
      `pr4-function-names.tsv`, keyed by the English name; a test holds the five files and the Designer to the same 113
      keys, every name to one the grammar can call, unique in its language and never another function's English name
- [x] 1.3 Check: the built package answers `SOMA`, `SUMA`, `SOMME` and `SUMME` for `SUM` in .NET, and `SUM` in `pt-PT`

## 2. The seam and the walk (A)

Files: `src/eQuantic.UI.Sheet/` (`Values/ISheetCalculator.cs`, `Values/SheetValue.cs`, `Values/SheetValueReader.cs`,
`Document/SheetDocument.cs`, new `Document/SheetRecalculation.cs`, `Editing/SheetController.cs`),
`src/eQuantic.UI.Sheet.Formulas/Calculation/` but `FormulaReferences.cs`, a new `Random` strategy in `src/eQuantic.UI.Compiler`, the engine's
transpiled twins. A and B agree first on the constructor of `FormulaStep`, the object of one recalculation that the
evaluator is given: what is owed, the clock, the dice and the ranges read

- [x] 2.1 `Recalculate(SheetRecalculation)` in place of `Dependents` and `Evaluate`; `SummingCalculator` moved to it; the
      walk evaluates as it orders, with every test of steps, cycles and structure green as they were
- [x] 2.2 A volatile cell waits for what it reads and the walk still owes; cycles through a wait; a formula that depends
      on its place recalculated when it moves. Each scenario of the spec fails without its half
- [x] 2.3 `SheetDocument.Now` in place of `SheetController.Now`; Excel's serials before 1 March 1900 in `SheetValue`, and
      an earlier date read as text
- [x] 2.4 `Random.Shared` crosses; `docs/DIAGNOSTICS.md` and its conformance
- [x] 2.5 Check: the chain, the chain with a volatile cell and the chain with one that waits, on both targets, against the
      budgets; the record written again in `formulas.budget.json`

## 3. The operand (B, at the same time as 2)

Files: `Evaluation/`, `Catalog/*.cs`, `Catalog/Functions/` (the 42 of tier 1), `Nodes/`, `Syntax/FormulaParser.cs`,
`Syntax/FormulaOperator.cs`, `Syntax/FormulaWriter.cs`, `Calculation/FormulaReferences.cs`

- [x] 3.1 An app's function answering a value and one answering a reference, on both sides through `AppBuild`, before the
      42 are edited
- [x] 3.2 `FormulaOperand` public, `FormulaReading`, the wider `FormulaArguments`, arguments evaluated when read; the 42
      return an operand, say how they read each parameter, and carry their `LocalName`; the lists of the later tiers
      (`FormulaTierTwo`, `FormulaTierTwoText`, `FormulaTierThree`, `FormulaTierFour`) added empty and read by
      `FormulaCatalog.Standard`, so groups 4 and 5 never edit it
- [x] 3.3 The range operator between two references, in the parser, the writer and the references a formula names
- [x] 3.4 Arrays: operators, lifted functions, shapes, the compressed axis
- [x] 3.5 Check: the fixture's tier 1 rows still agree with Excel, and with the twin in the four cultures

## 4. Statistics, conditions and lookup (A, after 2 and 3)

Files: new `Evaluation/FormulaPattern.cs`, `FormulaCriterion.cs`, `FormulaCells.cs`; `Catalog/Functions/` for the
conditional sums, the statistics, `SUMPRODUCT` and the thirteen of tier 4; `FormulaTierTwo.cs`, `FormulaTierFour.cs`

- [x] 4.1 The pattern, the criteria and a range's cells, each with its own tests, then the conditional functions
- [x] 4.2 The statistics and `SUMPRODUCT`
- [x] 4.3 The lookup functions; `OFFSET` and `INDIRECT` volatile, `INDIRECT` reading its text with the parser
- [x] 4.4 Check: their rows agree with Excel's save or are listed with a reason, and with the twin; 5 000 lookups and 5 000
      conditional sums over 5 000 rows recorded in the bench

## 5. Logic, text, numbers and dates (B, at the same time as 4)

Files: `Evaluation/FormulaCoercion.cs`, new `Evaluation/FormulaCalendar.cs`; `Catalog/Functions/` for the rest of tier 2
and the twenty of tier 3; `FormulaTierThree.cs` and `FormulaTierTwoText.cs`

- [x] 5.1 `IFS`, `SWITCH`, `XOR`, the text functions (`SEARCH` waits for 4.1's pattern), `VALUE` and what arithmetic reads
      from a text, the numbers, `RAND` and `RANDBETWEEN` through the calculator's source
- [x] 5.2 The calendar, then the date functions; `TODAY` and `NOW` through the step's clock
- [x] 5.3 Check: their rows agree with Excel's save or are listed with a reason, and with the twin in the four cultures

## 6. The names in the culture (one engineer, after 3; `FormulaCatalog.Standard` complete after 4 and 5)

Files: `Syntax/FormulaDialect.cs`, `Syntax/FormulaParser.cs` and `Syntax/FormulaWriter.cs` (the call's name),
`Syntax/FormulaEntry.cs`, `Assist/`, `Calculation/FormulaCalculator.cs`, `Directory.Build.targets`

- [x] 6.1 The two rules of a name, shown and stored; the completion and the hint through them
- [x] 6.2 `EqPackSourceLibrary` packs a source package's `.resx` files at their own paths, held by
      `EverySourceLibraryPacksItsSourcesTests` for each source library of the tree
- [x] 6.3 Check: conformance per culture (`=SOMA(1,5;2)`, `=SUMA`, `=SOMME`, `=SUMME`, `=É.NÃO.DISP`, `=E(`, `=Y(`, `=O(`) on
      both sides; and through the REAL consumer path once, the package packed to a local feed, an app of its own opened
      in `pt-BR` in a browser showing `=SOMA(1,5;2)`

## 7. The real thing and the close (one engineer)

- [x] 7.1 A sheet with `SUMIFS`, `COUNTIF`, `TEXTJOIN`, a `VLOOKUP` table and a column of dates in the dashboard and in
      PhotonDesktop, looked at in a browser, an edit and its undo included, and in the frame Photon draws, in English and
      in Portuguese; the README's two desktop captures, taken again, are the same pictures
- [x] 7.2 The package's cost recorded again (`EQ_UPDATE_FORMULA_PACKAGE_COST=1`), and the gzipped chunk before and after,
      from CI's report, in `docs/SPREADSHEET-PLAN.md`
- [x] 7.3 Documentation: the wiki in its five languages (Formulas: the catalogue by tier, the names in each culture,
      English accepted, `pt-PT`, references and arrays for an app's own function, what a column of lookups costs;
      Upgrading: the breaks of the proposal), `docs/SPREADSHEET-PLAN.md`, one ledger entry citing 7e, 7f, 7g and #989,
      and the company site searched for what this alters
- [x] 7.4 The public surface read as the API review, in `PublicAPI.Unshipped.<branch>.txt` of the two packages; the
      developer surface unchanged
- [x] 7.5 The full suites, on GitHub's Linux runner and the Mac's own here; the four samples build; OpenSpec validates strictly
- [x] 7.6 The follow-up issues opened with `scripts/new-issue.py`: an index by value, `FormulaNames.pt.resx`, the SDK's
      strings in French and German
- [x] 7.7 This change archived in this pull request, before it merges, and the four tiers, the names and the clock read
      in `openspec/specs`
