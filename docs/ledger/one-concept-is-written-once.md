- **2026-12-11 · One concept is written once, and an instrument fails the second copy**: a Task under #208
  ([#2198](https://github.com/eQuantic/equantic-ui/issues/2198)). A copy-paste detector over windows of six consecutive
  lines of code (blank lines, comments and imports left out) found 842 windows repeated in 137 pairs of files across the
  runtime's hand-written TypeScript and the C# the transpiled twins come from. `NoRepeatedCodeTests` now holds it: it
  finds the windows again on every run, compares the pairs of files with `repeated-code.baseline.txt`, and fails a pair
  that is new or has grown naming both places by file and line, while the baseline may only shrink and its regenerator
  writes a removal and refuses a copy. The first pull request made three of the runtime's pairs one implementation each:
  `index.ts` is `export *` of the aggregator `shared/runtime-exports.ts` plus the names a page's own code reaches beyond it
  (64 windows), a node's configuration type is derived from its wire shape in `nodes.ts` (33), and the sortable list and
  the drop zone share `dom/carry.ts`, the controller, the pointer carry and the keyboard carry (66), which also takes
  2,173 bytes gzipped off the served runtime, recorded as a delta of its own. The C# pairs
  (`MoneyInput` and `NumberInput`, `DatePicker` and `DateTimePicker`, the spreadsheet's `FormulaBar`, `StatusBar` and
  `Spreadsheet`) stay in the baseline for the second pull request. Proposed and archived through OpenSpec
  (`openspec/specs/working-agreement`).
