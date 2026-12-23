- **2026-12-22 · The code editor shows where a name stands, and renames it**: a person reading code in the editor could
  not see where else the name under the caret is used, and renamed it by replacing its text, which takes every other
  thing of that name with it. The places are now washed once the caret rests, one that writes the name apart from one
  that reads it, and F2 opens a field at the name, whose Enter writes what the app's language service answers as one
  undo step. Both are sessions a test drives with no screen (`CodeOccurrences`, `CodeRename`), shaped after LSP's
  `documentHighlight`, `prepareRename` and `rename`. With no service the same words of the text are washed, and F2 is
  the app's. The edits in other documents are handed to the app, because the editor holds one. The theme's subtle fills
  were not seen on the code's slab (1.02 to 1) and a primary wash at 12% took a type's ink under 4.5 to 1, so the
  washes are the muted ink at 12% and the primary at 9%, held by a test in both modes. A hundred seeded sessions over
  what Roslyn's semantic model binds in the engine's own project wash the same places and write the same text on both
  sides ([#1121](https://github.com/eQuantic/equantic-ui/issues/1121)). Proposed and archived through OpenSpec
  (`openspec/specs/code-occurrences`, `openspec/specs/code-rename`).
