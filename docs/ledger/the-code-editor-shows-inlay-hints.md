- **2026-12-22 · The code editor says inside the line what the code leaves unsaid**: `Add(1, true)` does not say what
  the 1 and the true are, and an IDE built on the SDK had nowhere to say it. A language service answers the parameter's
  name or the inferred type (`ICodeInlayHintProvider`, shaped after LSP's `inlayHint`), and it is drawn in the row, with
  what follows moved along. The room it takes is in the line's own map from a column to its cell (`CodeLineCells`), which
  the caret, the selection, a press and the marks already read, so none of them learned of hints. The map answered one
  cell for a column, and a hint made it three: where the text before ends, where the text after begins, and where the
  caret is between them. The first design took the caret's side from the hint's kind, but a type goes after a variable's
  name and before the parameter of a C# lambda, so the characters beside the hint say it. The muted ink a line number
  has read at 3.2:1 over the hint's wash in Material's light theme, so the secondary one draws it. 150 seeded sessions
  over a file of the engine put the same hints in the same cells on both sides
  ([#1124](https://github.com/eQuantic/equantic-ui/issues/1124)). Proposed and archived through OpenSpec
  (`openspec/specs/code-inlay-hints`).
