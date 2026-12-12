# Tasks

PR 2 of #989's four pull requests (design decision 9 of `a-sheet-calculates-its-formulas`), closing 7c (#2209). It
lands after PR 1, in either order with PR 3, and ends with the archive of this change.

## 1. References follow the grid (closes 7c)

- [x] 1.1 `Shift`: references moved by inserts and deletes, ranges widened and shrunk, `#REF!` written into the text;
      `ShiftRows`/`ShiftCols` follow only for the user's step, and the `SheetEdit` records the rewritten formulas'
      snapshots, which undo and redo restore after a shift that does not follow; verify every scenario of "References
      follow inserted and deleted rows and columns", the undo ones failing when undo re-derives from `#REF!` (`FormulaShifter` over the bound tree, never a parse; `SheetDocument.Shift` records each rewritten formula's snapshots in the edit, and undo restores them before shifting back, so it never re-derives from `#REF!`: with that restore removed, the delete-undo test gets `=#REF!+1` back)
- [x] 1.2 `Relocate`: the fill (copy, handle and the chords), Ctrl+Enter and off-the-grid `#REF!`; a claimed line never a
      series; verify "Filled down and across", "Ctrl+Enter" and "Off the grid" (`FormulaRelocator`; `SheetDocument.Relocated` for the fill, Ctrl+Enter from the active cell and the paste; a claimed line is never a series)
- [x] 1.3 The copy remembered and the internal paste relocating; the clipboard carrying what cells show; verify "Copied
      and pasted inside the sheet, and from elsewhere", and that a sheet with no calculator copies what it copied before (`SheetCopy` remembers the source, its inputs and the clipboard's text, only where a calculator is; the clipboard carries `Shown`; a cut remembers its formulas and pastes them unmoved until #986 binds it to the move)
- [x] 1.4 `Move` and `SheetController.MoveRange`, one undo step, with no gesture (#986 binds cut-and-paste and the border
      drag to it later); verify "A moved range takes its references along" (`FormulaMover`; `SheetController.MoveRange` writes through one `SheetWrite`, one undo step, and refuses a destination off the sheet or equal to the source)
- [x] 1.5 The fixture gains the structure cases, run in .NET and in the twin (`FormulaStructureTwinTests`: seven operation scripts, insert, delete, fill, Ctrl+Enter, copy, paste, move, undo and redo, run in .NET and in the twin in en-US, pt-BR, de-DE and fr-FR, every cell's input, shown text and value compared after each step; `FormulaStructureTests` holds the eleven scenarios in .NET, 24 of its 27 tests failing on the code before)
- [x] 1.6 Check against the real thing: in the dashboard and PhotonDesktop, rows and columns inserted and deleted under
      formulas from the context menu, a fill, a copy and paste, each undone (2026-12-11. The dashboard's `/sheet` in Chromium, en-US: `=B2*2` filled down with
      Cmd+D gives `=B4*2` in F4; `=B12+1` written over F12:F14 with Cmd+Enter, which is Ctrl+Enter on a Mac, gives
      `=B14+1` in F14; the copy of F2 carries `14.02`, what it shows, and its paste into F10 is `=B10*2` (126.18), driven
      through the page's own copy and paste events since the pane's automated Cmd+V raises none; after Escape the same
      text pastes as text; four undos give every cell back, F4's note included. The Studio's window, en-PT: the fill
      and Cmd+Enter alike, with decimal commas, and the undos; its paste is the same C# and is not driven there, since a
      background session may not touch the system clipboard. No gesture inserts or deletes a row yet, on either target
      (#985 binds the structure's keys and menus, D11 of the plan): those are held by `FormulaStructureTests` and by the twin's scripts in
      four cultures. Excel itself settled MoveRange's rule for a range a move overwrites: a cell and a whole range are
      `#REF!`, a range overwritten in part keeps its text, measured in Excel for Mac by cut and paste)
- [ ] 1.7 Documentation in this pull request: the wiki (Formulas: references that follow inserts, deletes, fills, copies and moves; the Components page's spreadsheet section on copying a formula) in English, Portuguese, Spanish, French and
      German, each section under the version mark of the release it ships in, on a wiki branch named like the pull
      request's; `docs/SPREADSHEET-PLAN.md` marking 7c delivered with what was measured; one ledger entry under
      `docs/ledger/` citing 7c and #989
- [x] 1.8 The public surface: every `PublicAPI.Unshipped.txt` that moved read as the API review; the developer
      surface unchanged (`DeveloperSurfaceContractTests` green with no regeneration) (one line: `SheetController.MoveRange(SheetRange source, CellRef to) -> bool`, in
      `eQuantic.UI.Sheet`; the formula package's surface did not move, and `DeveloperSurfaceContractTests` is green with
      no regeneration)
- [x] 1.9 The full local suites, one at a time under the locks: the runtime, every test project and Conformance;
      the four samples build; OpenSpec validates strictly (after a merge of main: the runtime's 4159, Compiler 3227, Native.Engine 5300, Web 2389,
      Server 752, Conformance 8941 and the small projects green; the two `MacRealWindowLifecycleTests` that timed out
      once while the machine slept pass alone; the four samples build; OpenSpec 140 strictly)
- [x] 1.10 Archive this change (`openspec archive references-follow-the-grid --yes`) in this pull request, before it
      merges, and verify that `openspec/specs/spreadsheet-formulas` reads its two requirements beside PR 1's