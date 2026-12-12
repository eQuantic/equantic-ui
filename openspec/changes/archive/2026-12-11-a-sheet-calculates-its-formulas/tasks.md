# Tasks

Seven sub-issues of #989 stand on the board (7a 8, 7b 13, 7c 8, 7d 13, 7e 8, 7f 8, 7g 5 points), delivered in four
pull requests, decided with Edgar on 2026-12-10 (design decision 9). This change is PR 1's, and closes 7a and 7b; each
later pull request carries the change of what it delivers and archives it before it merges:
`references-follow-the-grid` (PR 2, 7c), `a-formula-is-written-with-help` (PR 3, 7d) and
`the-catalogue-grows-and-speaks-the-culture` (PR 4, 7e, 7f and 7g). The group ends with its documentation, its surface,
its full suites and the archive of this change.

## 1. PR 1: the route and the engine (closes 7a and 7b)

### 7a, the route: a package of write-once C# reaches the browser

- [x] 1.1 eqc asks the type: one extension, `IsRuntimeProvided()` on the symbol, answering from the type's assembly
      (`RuntimeAssemblies`) before its namespace; every caller of `IsVocabularyNamespace` and
      `IsRuntimeProvidedNamespace` moves to it and the namespace-only methods go; prove it with a compiler test where a
      referenced assembly declares a type in `eQuantic.UI.Sheet.Formulas`, failing before the change (the type is
      imported from `@equantic/runtime`) and passing after
- [x] 1.2 `EqSourceLibrary.marker`: the pack writes it at `tools/source`'s root with the project's Compile items and
      DefineConstants, from the same question `EQuanticProjectSources.targets` asks; a test reads a packed package and
      compares the marker with what its compiler compiled
- [x] 1.3 `Sdk.targets` hands a marked package to eqc in the referenced-projects list (package mode, from
      `ReferencePathWithRefAssemblies` as the icon packs are found) and keeps a marked `ProjectReference` under the SDK's
      source root (source-tree mode); eqc reads the package's sources from the marker's list; verify with the
      referenced-projects test harness (`tests/eQuantic.UI.Compiler.Tests/ReferencedProjects`) over a solution with a
      third-party package, the spec's "A package written by someone else"
- [x] 1.4 The project `eQuantic.UI.Sheet.Formulas` (surface class `contract`, `PublicAPI.Shipped.txt` empty and
      `Unshipped.txt`), referencing `eQuantic.UI.Sheet`, packed with its marker, listed where the release's packages are
      listed (`scripts/check-package-surface.cs` reads it)
- [x] 1.5 Measure a cold build and a hot-reload rebuild of the dashboard sample with and without the package, record
      the numbers in the bench's file and a ceiling at twice them in a test that fails
      (mechanism over a synthetic 300-class catalogue, `ASourcePackageHasACostTests` and `source-library-cost.json`; over
      the real package, `TheFormulaPackageHasACostTests` and `formulas-package-cost.json`: eqc's own build of the package's
      sources and a page that seeds the dashboard's formulas, 80 modules, cold 964 ms against 21 ms without the package,
      a save of the page 654 ms against 19 ms, each held to twice its record and the work exact. On the dashboard itself
      (`scripts/measure-edit-to-view.cs web`, and `--screen sheet` for the spreadsheet's page, the one that reaches the
      package), the fastest warm save of the whole path: the sheet's 968 ms with the package against 285 ms without it,
      median 1348 against 313, slowest 1928 against 387, and a save of a page that does NOT reach the package 891 ms
      against 270 (eqc 786 against 175), which the work counters cannot see (1 file compiled, 1 module written in both).
      Inside the 1.5 s budget by its fastest and its median, not by its slowest, on a machine at a load of 7 to 12. A
      whole cold build of the sample moved from 41 to 160 s with the load alone and resolves nothing: eqc's cold build is
      the number. The 4x of a save that does not reach the package is open, see the report)
- [x] 1.6 Check against the real thing: pack the SDK and the package to a local feed (the wiki's BuildFlow recipe), build
      an app that references the package from it, and see its bundle hold the package's modules and its served
      `runtime.js` equal to an app's without it; the spec's "The consumer's path" and "An app that does not calculate"
      (done with the real package: the SDK set and `eQuantic.UI.Sheet.Formulas` packed at 1.0.0-dev into a feed of its
      own, a private `NUGET_PACKAGES`, two apps on `<Project Sdk="eQuantic.UI.Sdk">`, one with a `PackageReference` to the
      package and a page that gives its sheet a `FormulaCalculator`, one without. The first's `HomePage.js` holds 80
      classes, 38 of them `Formula*`, 73 793 bytes against 623, and `eQuantic.UI.Sheet.Formulas` is in its
      `equantic.projects.txt` by the marker; `wwwroot/_equantic/runtime.js` is `9e133ab9…b83dbe57` in both, and is the
      Server package's `tools/runtime/runtime.js` byte for byte)

### 7b, the engine computes

- [x] 1.7 Measure before writing: in .NET (`dotnet fsi`) and through the transpiler, whether
      `CultureInfo.CurrentCulture.TextInfo.ListSeparator`, `double.ToString("G15", CultureInfo.InvariantCulture)`,
      `Math.Round(x, n, MidpointRounding.AwayFromZero)` and `string.Compare(a, b, StringComparison.OrdinalIgnoreCase)`
      cross and answer as .NET does; a gap is filed and fixed in the transpiler first (principle 14)
      (measured: `ToString("G15")`, `Math.Round(…, AwayFromZero)` and `string.Compare(…, OrdinalIgnoreCase)` cross and answer
      as .NET does in `en-US`, `pt-BR`, `de-DE` and `fr-FR` (`FormulaPrimitivesConformanceTests`); `TextInfo.ListSeparator`
      was refused, EQ2004, and now crosses as the culture's own value (`CultureFormatBridge`'s `textInfo`, `utils/culture.ts`,
      `TextInfoStrategy`), read in `en-US`, `pt-BR`, `de-DE`, `de-CH`, `fr-FR` and the invariant culture on both sides)
- [x] 1.8 The seam (`eQuantic.UI.Sheet`): `ISheetCalculator` as design decision 2 states it, `SheetCellInput`,
      `SheetShift`, `ISheetEntryAssist` declared; `SheetDocument` binds every write, binds and computes what it holds
      when a calculator is set, refuses a calculator a second document holds, and recalculates once per `SheetStep`;
      `SheetController(rows, cols, calculator)`; every controller command in one step; the `PublicAPI` lines and the
      `*REMOVED*` lines of the two members that change; the transpiled twins regenerated; verify engine tests for "Only
      what follows", "One step, one recalculation" and "A loaded value is followed" with a test calculator, each failing
      against #2206's seam
- [x] 1.9 The parser: tokenizer and recursive descent, the formula nodes, normalisation on commit, the invalid entry
      refused with the code surface's `Invalid` and `Description` and the page's words (`SdkStrings`); verify the
      grammar requirement's scenarios, and a table of every operator pair pinned for precedence and associativity
- [x] 1.10 The evaluator and `FormulaArguments`: coercion, comparison across kinds, error propagation without
      exceptions, dates; verify the "Values are computed as Excel computes them" scenarios
- [x] 1.11 The graph: `Dictionary<long, FormulaNode>` read at bind and per changed cell, node objects walked in Kahn's
      order with no recursion, the area index for ranges, volatile cells, cycles holding 0 with `Circular`; the status
      bar's words and the surface's announcement; verify "A chain of 100 000 cells", "Two cells that read each other"
      and "The cycle broken"; the most plausible wrong fix (a recursive evaluation) fails the chain in the runtime
- [x] 1.12 The catalogue: `FormulaCatalog`, `FormulaFunction`, `FormulaParameter`, `FormulaCategory`, tier 1 exactly as
      the spec lists it, `With` refusing a taken name, `Without`; verify the catalogue requirement's scenarios on both
      targets, the app's own function included
      (done on .NET: `FormulaCatalogTests` and `FormulaFunctionsTests`, and the part-2 scenarios re-run against the real
      `SQRT`, `NA`, `IFERROR` and `COUNT`; the twin half waits for 1.17. The spec lists 42 functions, not the 43 its
      heading and the design's say: the list is what is built and pinned)
- [x] 1.13 Excel's form stored, the culture's shown: `Display` and `Store` with the culture's decimal and list
      separators and boolean words; verify "Typed in Portuguese" and "The same sheet in two cultures"
- [x] 1.14 The fixture's source: `formulas.fixture.tsv` written with every tier-1 function, operator and coercion case
      and each scenario's formula, and a generator in the test project (`System.IO.Compression` and `XmlWriter`)
      writing from it an unsaved `formulas.source.xlsx`, whose cells hold the inputs and the formulas and no cached
      value
      (`tests/Fixtures/formulas.fixture.tsv`, `FormulaFixtureSource` and `FormulaFixtureSourceTests`; the source is
      written by `EQ_WRITE_FORMULAS_SOURCE=<path>` on that test class)
- [x] 1.15 HAND THE SOURCE TO EDGAR: the generated `formulas.source.xlsx` is handed to him (its path in the pull
      request's conversation); he opens it in Excel for the web and saves it; the file he returns is committed as
      `tests/Fixtures/formulas.xlsx` exactly as it came back, and its `docProps/app.xml` names the Excel that saved it.
      Tasks 1.16 and 1.17 wait for it (Excel for the web, English (United States), saved it on
      2026-12-11; `docProps/app.xml` names Microsoft Excel Online. A first download came back with no value cached,
      `calcCompleted="0"`: Excel for the web writes what it computed only when it saves, and a workbook with no change
      is never saved, so one cell was written and cleared to make it save)
- [x] 1.16 The test reading each `<f>` and Excel's cached `<v>`, evaluating the formula and comparing; the known
      differences list (`formulas.differences.txt`), which may only shrink (`FormulaExcelAgreementTests` over `FormulaExcelWorkbook`:
      375 of the 392 cases agreed at first. Eleven were tier 1 answering otherwise, each fixed and held by a test that
      fails without it: a literal keeps fifteen significant digits, `INT` and `TRUNC` take their number at fifteen,
      `(-8)^(1/3)` is the odd root, text compares by the culture's collation, the left operand's failed reading comes
      before the right's error, a whole number outside 32 bits is `#VALUE!`, and `LOWER("İ")` is `i`. The six `DATE`
      cases are the list's only lines, until 7f)
- [x] 1.17 Conformance: the twin of the package built through `AppBuild` over a test app that references it, the
      fixture's formulas run under Bun in `en-US`, `pt-BR`, `de-DE` and `fr-FR` against .NET; verify "The same on both
      targets"
      (`FormulaTwinConformanceTests` over `FormulaTwin`: the package's own sources as a `Solution.SourcePackage`, the
      harness's framework gaining `eQuantic.UI.Sheet`, the 392 fixture cases run in four cultures on both sides,
      value and shown text compared, and four answers pinned to what Excel computes. Compared with .NET, not with
      Excel, whose saved workbook 1.15 and 1.16 wait for. It found the two compiler gaps the first build of the twin
      met, #2222 and #2223, fixed in the same change, and fails without the first: `ReferenceError: FormulaMissing
      is not defined`. The `DATE` rows of the fixture answer `#NAME?` on both sides until 7f)
- [x] 1.18 The budget in the spreadsheet bench: the 100 000-cell chain's recalculation (100 ms .NET, 400 ms runtime)
      and its binding (twice its first measurement), the running-total sheet recorded; a test fails above each
      (`FormulaBudgetTests` in .NET and `FormulaBudgetConformanceTests` under Bun, against `tests/Fixtures/formulas.budget.json`,
      written by `EQ_UPDATE_FORMULA_BUDGET=1`: recalculation 62 ms against 100 in .NET and 215 ms against 400 in the
      runtime, binding 325 and 622 ms. The budgets are held when the record is written; on every run each time is held
      to an order of magnitude above its record, as the perf harness holds its times, since the first CI run measured
      the runtime's recalculation at 621 ms and its binding at 2113 ms on shared runners. The sheet of running totals is recorded at 5 000
      rows, not 100 000: it is quadratic, 100 000 rows being five billion reads. A walk that recurses down the chain
      fails the runtime's tests with `RangeError: Maximum call stack size exceeded.`)
- [x] 1.19 Check against the real thing: the dashboard's `/sheet` in Chromium and PhotonDesktop's Spreadsheet section,
      with the package: formulas typed in `en-US` and `pt-BR`, an error, a cycle in the status bar and read aloud, a
      chain recalculated
- [x] 1.20 Documentation in this pull request: the wiki (a new page, Formulas: opting in, the grammar, tier 1, an app's own function, the stored and shown forms; PackageArchitecture: a source library; Upgrading: the seam's break and its migration line) in English, Portuguese, Spanish, French and
      German, each section under the version mark of the release it ships in, on a wiki branch named like the pull
      request's; `docs/SPREADSHEET-PLAN.md` marking 7a and 7b delivered with what was measured; one ledger entry under
      `docs/ledger/` citing 7a and 7b and #989 (the wiki's branch: Formulas in five languages, then what
      the review's fixes changed, a failing function's `#VALUE!`, a name shaped like a cell, the semicolon where a
      culture's separators collide and the value a screen reader hears; its guards green against it)
- [x] 1.21 The public surface: every `PublicAPI.Unshipped.txt` that moved read as the API review; the developer
      surface unchanged (`DeveloperSurfaceContractTests` green with no regeneration) (the review found the package's
      `FormulaTokenKind`, `FormulaOperator` and `FormulaSpan` public with no public member reaching them, and made them
      internal; `eQuantic.UI.Sheet` replaces the controller's constructor, its one `*REMOVED*` line, with one that takes a
      calculator)
- [x] 1.22 The full local suites, one at a time under the locks: the runtime, every test project and Conformance;
      the four samples build; OpenSpec validates strictly (after the review's fixes and a merge of main: the runtime's 4159, Compiler 3211,
      Native.Engine 5161, Web 2373, Server 752, Conformance 8908 and the small projects green; the dashboard, SharedLibrary,
      PhotonDesktop and WalletMobile build; the build cost tests run in a collection of their own, since beside the rest of
      the compiler suite a cold build read 3136 ms against a record of 964)
- [x] 1.23 Archive this change (`openspec archive a-sheet-calculates-its-formulas --yes`) in this pull request, before
      it merges, and verify that `openspec/specs/spreadsheet-formulas` reads PR 1's requirements, that
      `openspec/specs/transpiler-bcl` reads the list separator's, and that `openspec validate --all --strict` passes
      with the three later changes still open
