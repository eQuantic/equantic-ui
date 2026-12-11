# Tasks

PR 3 of #989's four pull requests (design decision 9 of `a-sheet-calculates-its-formulas`), closing 7d (#2210). It
lands after PR 1, in either order with PR 2, and ends with the archive of this change.

## 1. The editing experience (closes 7d)

- [ ] 1.1 `ISheetEntryAssist` implemented by the package: the formula language's tokens, `References`, `ReferenceSlot`,
      `CycleAnchor`, the completion and signature providers over the catalogue; `SheetEntryLanguage` taking the
      assist's language for a claimed entry; engine tests for each
- [ ] 1.2 `SheetTheme.References` (default `DataPalette.Series`) in the vocabulary and its TypeScript twin; `EntryLines`
      drawing each reference's span in its tint; `Spreadsheet` outlining each range in the overlay layer; verify "Three
      references" and "A theme's colours" on both targets
- [ ] 1.3 `SheetEditMode.Point` (appended; `EnumValueAbiTests`), arrows, Shift, a press and a drag writing references,
      F2 switching; verify "Arrows and Shift" and "A press after an operator" through the web's door and Photon's host
- [ ] 1.4 F4 (⌘T on a Mac) through the keymap as a command; verify "The cycle"
- [ ] 1.5 The completion list and the argument hint drawn over the grid and under the formula bar from the entry's
      sessions (the open question of the design of `a-sheet-calculates-its-formulas` settled first); verify
      "Completion" and "The argument hint"
- [ ] 1.6 Goldens: a formula with three references being edited, the cell editor, the formula bar and the grid's
      outlines, on Photon's reference renderer and in Chromium; a golden changes only with a reviewed picture
- [ ] 1.7 Check against the real thing: in Chromium and a PhotonDesktop window, a formula built by Point mode with the
      arrows and the mouse, F4, a completion accepted with Tab, the hint following the caret, an input method's
      composition inside a formula
- [ ] 1.8 Documentation in this pull request: the wiki (Formulas: editing, Point mode, F4, completion and hints; the Components page's spreadsheet section) in English, Portuguese, Spanish, French and
      German, each section under the version mark of the release it ships in, on a wiki branch named like the pull
      request's; `docs/SPREADSHEET-PLAN.md` marking 7d delivered with what was measured; one ledger entry under
      `docs/ledger/` citing 7d and #989
- [ ] 1.9 The public surface: every `PublicAPI.Unshipped.txt` that moved read as the API review; the developer
      surface unchanged (`DeveloperSurfaceContractTests` green with no regeneration)
- [ ] 1.10 The full local suites, one at a time under the locks: the runtime, every test project and Conformance;
      the four samples build; OpenSpec validates strictly
- [ ] 1.11 Archive this change (`openspec archive a-formula-is-written-with-help --yes`) in this pull request, before it
      merges, and verify that `openspec/specs/spreadsheet-formulas` reads its four requirements beside the ones
      already there
