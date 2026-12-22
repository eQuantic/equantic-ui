## Why

Closes #1120, a part of slice 6 of docs/CODE-EDITOR-PLAN.md (#603, under the code editor's epic #419). The
editor's find bar takes plain text and ignores case, with no way to say otherwise, and nothing replaces. A
person who renames a field, or changes every call of a method to another shape, leaves the editor to do it.
Since #1131 a `Regex` answers in the browser what it answers in .NET, so one pattern can be searched on both
targets.

## What Changes

For a developer using the SDK, and for the person in the editor it gives them:

- The find bar has three toggles: match case (⌥⌘C), whole word (⌥⌘W) and regular expression (⌥⌘R), Alt+C,
  Alt+W and Alt+R on Windows and Linux, as VS Code has them. A pattern is .NET's `Regex` syntax on both
  targets, and one that does not parse says why under the field.
- ⌥⌘F (Ctrl+H) opens the bar with a replace field. Replace writes over the match the selection is on and goes
  to the next one, and replace all writes over every match as one undo step. In a regular expression the
  replacement reads .NET's substitutions (`$1`, `${name}`, `$&`, `$$`), and `\n`, `\t` and `\\`.
- ⌘F takes the selection, when it is on one line, as what to look for. ⌘G and ⇧⌘G (F3 and ⇧F3 everywhere) go to
  the next match and the one before from the code as from the bar, and ⌥Enter selects every match.
- The bar says where the person is: "3 of 12", or "No results".
- `CodeEditorController.Find` is the session an app drives: what is looked for, its matches, the replacement
  and the same steps as methods. The commands (`Find`, `FindReplace`, `FindNext`, `FindPrevious`,
  `ToggleFindMatchCase`, `ToggleFindWholeWord`, `ToggleFindRegex`, `ReplaceOne`, `ReplaceAll`,
  `SelectAllMatches`) run from a menu through `Execute`, and `KeyBindings` rebinds them in the bar too.
- `CodeSearch` is what is looked for: the text, and the three choices. `FindAll` and `FindNext` take it, and so
  does `CodeEditor.Search`.
- A `Shortcut` can belong to one keyboard tradition: `convention: KeyboardConvention.Apple` answers on a Mac
  alone, so a screen can bind ⌥⌘F there and Ctrl+H elsewhere.

**BREAKING**: `CodeEditor.Search` is a `CodeSearch?` and `SearchMatchCase` goes; `FindAll(string, bool)` and
`FindNext(string, bool, bool)` take a `CodeSearch`. An app writes `Search = new CodeSearch("total")`.

The parts it reaches: the vocabulary (`Shortcut`), both realizers (the binding's convention), the engine
(`eQuantic.UI.Code`: the session, the matcher, the commands and the keymap), the components (`CodeEditor` and
its bar), the runtime's transpiled twins, and the interface strings in every language the SDK speaks.

## Capabilities

### New Capabilities

- `code-find`: what is looked for and how, the walk through the matches, replacing one and all, and the bar.

### Modified Capabilities

- `keyboard-shortcuts`: a shortcut that belongs to one keyboard tradition.

## Impact

- `src/eQuantic.UI.Primitives` (`Shortcut`), `src/eQuantic.UI.Web`, `src/eQuantic.UI.Native.Components`,
  `src/eQuantic.UI.Runtime/src/dom/shortcuts.ts` and its lowering.
- `src/eQuantic.UI.Code/` (Find, Editing), `src/eQuantic.UI.Components/` (`CodeEditor`, a `CodeFindBar`, the
  strings), the transpiled twins.
- A page with a `CodeEditor` loads the runtime's `regex.js`, 9.3 KB compressed, which no other page does.
- Tests in the engine, the components on Photon, the runtime and the conformance suite; the dashboard sample's
  code screen; the wiki's CodeEditor page in its five languages.
- The Option chords answer on a Mac once #2629 lands. The buttons do not wait for it.
