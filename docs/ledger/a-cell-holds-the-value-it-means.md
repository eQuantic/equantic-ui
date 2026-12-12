- **2026-12-10 · A spreadsheet cell holds the value it means**: slice 5 of the spreadsheet's plan, a sub-issue of
  the epic #981 ([#987](https://github.com/eQuantic/equantic-ui/issues/987)). Every cell was a string, so `1234567`
  stood on the left, `7,01` on a pt-BR page was a word, a long text was cut with an ellipsis and the fill handle
  only tiled. A cell now keeps its input and, beside it, the value it means (`SheetValue`: a number, text, a boolean,
  a date or an error), read once when the input is written, in the app's culture by .NET's own rules and Excel's
  grouping (`1,000` is a thousand and `7,01` is text in en-US), with the culture's words for true and false and Excel's
  seven error codes. `SheetDocument` answers `GetValue`, takes `SetValue` and reads through `Reader`, and
  `ISheetCalculator` is the seam the formulas of #989 plug into; without one `=7*6` is text. A cell draws by its
  value's kind, a long text runs over the empty cells after it and a number too wide shows `###`; the fill handle
  continues a series, fills down to the data beside it on a double-click and clears what it leaves when dragged back;
  an entry offers its column's own text; the status bar counts a number or a date by its value. The engine and its
  twin read every input alike in en-US, pt-BR, de-DE and fr-FR. Filed on the way: `EdgeInsets.Horizontal` and
  `Vertical` cross to the browser as `undefined`
  ([#2202](https://github.com/eQuantic/equantic-ui/issues/2202)). Proposed and archived through OpenSpec
  (`openspec/specs/spreadsheet`).
