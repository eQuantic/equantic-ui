# Tasks

PR 4 of #989's four pull requests (design decision 9 of `a-sheet-calculates-its-formulas`), closing 7e (#2211), 7f
(#2212) and 7g (#2213). It lands after PR 1, in any order with PR 2 and PR 3, and ends with the archive of this change.

## 1. The rest of the catalogue and the names in the culture (closes 7e, 7f and 7g)

### The fixture for PR 4

- [ ] 1.1 The fixture's source regenerated with the rows of tiers 2 to 4 and handed to Edgar again for Excel for the
      web, as task 1.15 of `a-sheet-calculates-its-formulas` was, before any tier is written against it; the saved
      file committed as it came back

### 7e, tier 2: statistics, logic and text

- [ ] 1.2 The tier's functions, each measured in .NET where .NET decides it, with their fixture rows saved in Excel;
      conformance on both sides; the known differences recorded per row (collation)
- [ ] 1.3 Check against the real thing: a sheet using `SUMIFS`, `COUNTIF` and `TEXTJOIN` in the dashboard and Photon

### 7f, tiers 3 and 4: dates, lookup and reference

- [ ] 1.4 The date functions over Excel's serials (`EDATE` to the month's last day, `WEEKDAY`'s types); `TODAY` and
      `NOW` volatile through the controller's clock (`SheetController.Now`), so tests pin them
- [ ] 1.5 The lookup functions; `OFFSET` and `INDIRECT` volatile, `INDIRECT` reading its text with the parser
- [ ] 1.6 Fixture rows saved in Excel; conformance on both sides; the budget unchanged with a volatile cell in the chain
- [ ] 1.7 Check against the real thing: a `VLOOKUP` table and a date column in the dashboard and Photon

### 7g, function names in the culture

- [ ] 1.8 A resx of the catalogue's names per culture the wiki speaks (pt-BR, es, fr, de), read through the typed
      accessor and reaching the browser as a referenced project's catalogue does; `Display` and `Store` translate
      names; completion offers the culture's names where PR 3 has landed, since it lists the names `Display`
      writes
- [ ] 1.9 Conformance per culture: a formula typed `=SOMA(1,5;2)` in pt-BR stored as `=SUM(1.5,2)` on both sides
- [ ] 1.10 Documentation in this pull request: the wiki (Formulas: the catalogue by tier and the names in each culture) in English, Portuguese, Spanish, French and
      German, each section under the version mark of the release it ships in, on a wiki branch named like the pull
      request's; `docs/SPREADSHEET-PLAN.md` marking 7e, 7f and 7g delivered with what was measured; one ledger entry under
      `docs/ledger/` citing 7e, 7f and 7g and #989
- [ ] 1.11 The public surface: every `PublicAPI.Unshipped.txt` that moved read as the API review; the developer
      surface unchanged (`DeveloperSurfaceContractTests` green with no regeneration)
- [ ] 1.12 The full local suites, one at a time under the locks: the runtime, every test project and Conformance;
      the four samples build; OpenSpec validates strictly
- [ ] 1.13 Archive this change (`openspec archive the-catalogue-grows-and-speaks-the-culture --yes`) in this pull
      request, before it merges, and verify that `openspec/specs/spreadsheet-formulas` reads the catalogue of four
      tiers, the names in the culture and the clock and lookup requirement
