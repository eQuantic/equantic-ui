# Tasks

PR 2 of #989's four pull requests (design decision 9 of `a-sheet-calculates-its-formulas`), closing 7c (#2209). It
lands after PR 1, in either order with PR 3, and ends with the archive of this change.

## 1. References follow the grid (closes 7c)

- [ ] 1.1 `Shift`: references moved by inserts and deletes, ranges widened and shrunk, `#REF!` written into the text;
      `ShiftRows`/`ShiftCols` follow only for the user's step, and the `SheetEdit` records the rewritten formulas'
      snapshots, which undo and redo restore after a shift that does not follow; verify every scenario of "References
      follow inserted and deleted rows and columns", the undo ones failing when undo re-derives from `#REF!`
- [ ] 1.2 `Relocate`: the fill (copy, handle and the chords), Ctrl+Enter and off-the-grid `#REF!`; a claimed line never a
      series; verify "Filled down and across", "Ctrl+Enter" and "Off the grid"
- [ ] 1.3 The copy remembered and the internal paste relocating; the clipboard carrying what cells show; verify "Copied
      and pasted inside the sheet, and from elsewhere", and that a sheet with no calculator copies what it copied before
- [ ] 1.4 `Move` and `SheetController.MoveRange`, one undo step, with no gesture (#986 binds cut-and-paste and the border
      drag to it later); verify "A moved range takes its references along"
- [ ] 1.5 The fixture gains the structure cases, run in .NET and in the twin
- [ ] 1.6 Check against the real thing: in the dashboard and PhotonDesktop, rows and columns inserted and deleted under
      formulas from the context menu, a fill, a copy and paste, each undone
- [ ] 1.7 Documentation in this pull request: the wiki (Formulas: references that follow inserts, deletes, fills, copies and moves; the Components page's spreadsheet section on copying a formula) in English, Portuguese, Spanish, French and
      German, each section under the version mark of the release it ships in, on a wiki branch named like the pull
      request's; `docs/SPREADSHEET-PLAN.md` marking 7c delivered with what was measured; one ledger entry under
      `docs/ledger/` citing 7c and #989
- [ ] 1.8 The public surface: every `PublicAPI.Unshipped.txt` that moved read as the API review; the developer
      surface unchanged (`DeveloperSurfaceContractTests` green with no regeneration)
- [ ] 1.9 The full local suites, one at a time under the locks: the runtime, every test project and Conformance;
      the four samples build; OpenSpec validates strictly
- [ ] 1.10 Archive this change (`openspec archive references-follow-the-grid --yes`) in this pull request, before it
      merges, and verify that `openspec/specs/spreadsheet-formulas` reads its two requirements beside PR 1's
