- **2026-12-24 · A reader follows the caret through long code.** A code field handed TalkBack and Narrator the lines
  around its caret, ten on each side, and those are other lines after every move: TalkBack compares where the caret is
  with where it was, so from the eleventh line down it said one character of each line, and a span Narrator held read
  other text once the caret moved. Both are handed the whole text now, which a surface answers in `ReadWhole()`, and
  Android the hundred thousand characters around the caret of a longer one. On an emulator, twenty-five lines down and
  two up through a file of forty, each move reads the line it crossed. The same node had lost its value since
  0.3.0-preview.1: a slider, a combobox and a field with no caret said their name in its place
  ([#2262](https://github.com/eQuantic/equantic-ui/issues/2262),
  [#2892](https://github.com/eQuantic/equantic-ui/issues/2892)).
