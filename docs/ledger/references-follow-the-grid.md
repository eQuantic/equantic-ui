- **2026-12-11 · A formula's references follow the grid**: 7c of the spreadsheet's slice 7
  ([#2209](https://github.com/eQuantic/equantic-ui/issues/2209), of
  [#989](https://github.com/eQuantic/equantic-ui/issues/989)). Rows and columns inserted or deleted move every
  reference past the band, widen or shrink a range and write `#REF!` into the text of a reference wholly inside a
  deleted band, and an undo gives each formula's text and value back exactly from the snapshots the edit records. A
  fill, Ctrl+Enter and a paste of what the sheet copied write each formula with its relative references moved by the
  distance from its source, anchored ones held and `#REF!` off the grid, never as a series; a paste from elsewhere is
  written as typed, and a copy puts on the clipboard what the cells show. `SheetController.MoveRange` moves a range in
  one undo step, with no gesture bound to it until #986. Measured by the spec's eleven scenarios in .NET and by seven
  operation scripts run in .NET and in the browser's twin in `en-US`, `pt-BR`, `de-DE` and `fr-FR`. The sheet's repeated
  code is folded in the same pull request
  ([#2239](https://github.com/eQuantic/equantic-ui/issues/2239)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet-formulas`).
