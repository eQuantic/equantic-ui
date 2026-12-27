- **2026-12-27 · A line of code that stays in view keeps its elements through a scroll**
  ([#3114](https://github.com/eQuantic/equantic-ui/issues/3114)): in a browser a `CodeEditor` and a `CodeDiff` wrote every
  visible line again on each step of a scroll, since the rows of a `CodeBlock` were matched by where they stood in the window,
  and made all of them again as the caret's line left the view, since the layer they stand in came and went with the last mark.
  A row is named by its place in the file now, and the layer stands. The first run of the editors' benchmark found it (#3081).
  Proposed and archived through OpenSpec (`openspec/specs/code-editor`, `openspec/specs/code-diff`).
