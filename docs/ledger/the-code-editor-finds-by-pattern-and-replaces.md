- **2026-12-22 · The code editor finds by pattern, and replaces**: the find bar took plain text, ignored the case with
  no way to say otherwise, and nothing replaced. `CodeEditorController.Find` is now a session an app drives with no
  screen: a `CodeSearch` (the text, the case, the whole word, the regular expression), its matches, the walk through
  them, one replacement and all of them as one undo step. The bar draws that session and keeps nothing, and its ten
  commands are the keymap's, so a key an app rebinds answers in the code and in the bar. A pattern is .NET's on both
  targets, which #1131 made possible, and one that cannot be searched says why under the field. A `Shortcut` can belong
  to one keyboard tradition, because ⌥⌘F is a Mac's and Ctrl+H everyone else's, and an Alt+C bound for Windows would
  take the ç a Mac types with it. 150 seeded sessions of find and replace run on both sides, and the first run found the
  one place they part: a browser compares a backreference that ignores the case by another rule, so in a page that
  pattern is refused, with the reason, until the case is matched. `CodeEditor.Search` is a `CodeSearch`, and
  `SearchMatchCase` is gone ([#1120](https://github.com/eQuantic/equantic-ui/issues/1120)). Proposed and archived
  through OpenSpec (`openspec/specs/code-find`).
