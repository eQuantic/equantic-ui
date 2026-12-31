- **2026-12-22 · The code editor draws what is inside what**: a guide goes down each level of the indentation, the one of
  the block the caret is in stronger, and each pair of brackets has one of three colours by its depth, with a fourth for
  a bracket that closes nothing. No language service is asked: `CodeIndentGuides` reads the lines in view, each
  once until the text changes, and the brackets are held per line beside the grammar's tokens. An empty line took the most care. In C# the block goes on
  through it to the brace that closes it, and in Python nothing closes a block, so the line after one is out of it, which
  is now a rule of the language (`BlocksEndByIndentation`). A bracket in a string counts for nothing, and
  that meant teaching the grammars what a string is: a quoted key of JSON, a character given to an attribute, the title of
  a `#region`, and a regular expression, which TypeScript's had never read and which two divisions on a line look just
  like. Markup and prose colour no bracket, since `:-(` is no mistake. A line's colours are the same list while they say
  the same, so a key still draws one row. The four colours are kinds of token a theme answers, and each reads at 4.5:1 or more on the code's surface in
  every theme the SDK ships. 200 seeded sessions of edits over a file of the engine gave the same colours and the same
  guides on both sides ([#1125](https://github.com/eQuantic/equantic-ui/issues/1125)). Proposed and archived through
  OpenSpec (`openspec/specs/code-structure`).
