- **2026-12-22 · The code editor lists what can be done at the caret, and formats**: the editor showed a problem and left
  the person to fix it by hand, though the language service that found it knows the fix, and an IDE built on the SDK had
  a formatter and nowhere to hand it. A light bulb now stands by the line that has something to offer, a press on it or
  ⌘. lists it, and what is chosen is written as one undo step. ⇧⌥F formats the document and ⌘K ⌘F the selection. Both are
  sessions a test drives with no screen (`CodeActions`, `CodeFormatting`), shaped after LSP's `codeAction`,
  `codeAction/resolve`, `formatting` and `rangeFormatting`. The list is the completion's, drawn as the code surface's
  options, because the keyboard stays in the code and only its input can tell a screen reader which row the arrows are
  on. Most formatters answer the whole text again, and one edit over all of it sends every caret to the end and opens
  every fold, so an answer is narrowed to what differs before it is written, and what is folded stays folded: 50,000
  lines take under 300 ms in the browser's twin. Seeded sessions run on both sides over a file of the engine's own, with Roslyn's formatting of all of
  it ([#1122](https://github.com/eQuantic/equantic-ui/issues/1122)). Proposed and archived through OpenSpec
  (`openspec/specs/code-actions`, `openspec/specs/code-formatting`).
