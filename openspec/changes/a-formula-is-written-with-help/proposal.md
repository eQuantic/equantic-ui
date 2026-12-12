# Proposal

Closes #2210 (7d), the third of four pull requests of #989, slice 7 of the spreadsheet plan
(`docs/SPREADSHEET-PLAN.md` §7), itself a sub-issue of the epic #981. Builds on `a-sheet-calculates-its-formulas`
(PR 1, 7a and 7b), whose decisions "6. The editing experience, through the code engine" and "9. Slicing, decided with
Edgar (2026-12-10)" are this change's starting point; that change is archived, so its design is read under
`openspec/changes/archive/2026-12-11-a-sheet-calculates-its-formulas/`. This change's `design.md` answers that
design's open question and records where decision 6 did not hold against the code.

## Why

Since PR 1 a sheet calculates, but a formula is typed as plain text: nothing shows which cells it reads, a reference is
written only by typing it, and the catalogue's names are found only by knowing them. Excel marks each reference in
the entry and outlines the range it names on the grid, writes a reference from an arrow, a press or a drag (Point
mode), cycles a reference's anchors with F4, completes function names and hints their arguments. The general
capability: an entry whose language a calculator owns is edited with that language's help, on every target.

## What Changes

For a developer, nothing to write: an app that passes `new FormulaCalculator()` to its `SheetController` gets all of
this in the browser and in a Photon window.

- **Each reference is coloured.** In the cell's editor and the formula bar each reference of a formula being edited
  is drawn in a tone of the theme's sheet slot, as Excel draws it, and the range it names is outlined on the grid in
  the same tone. The default tones are derived from the theme's data series, each hue kept and its lightness moved
  until the text reaches 4.5:1 against the cell, in light and dark mode (measured, `design.md` decision 4); a theme may
  name its own (`SheetTheme.References`).
- **Point mode.** Where an operand may start, an arrow writes the reference of a cell next to the edited one, Shift
  stretches it to a range, Ctrl moves it to the data's edge, a press on the grid writes a cell's reference and a drag a
  range's; F2 leaves for Edit mode.
- **F4 (⌘T on a Mac)** cycles the reference at the caret, or every one selected, through `$A$1`, `A$1`, `$A1` and `A1`.
- **Completion and the argument hint.** A name being typed opens a list of the catalogue's names, the app's own
  included; Tab writes the name and `(`. Inside a call a hint shows the parameters with the culture's argument
  separator and marks the one the caret is in. The list and the hint are the code editor's own, drawn over the grid
  under the cell, or under the formula bar when it holds the caret, and the door the keyboard is in names the list
  for a reader.
- **Breaks (preview; none an app meets).** `ISheetEntryAssist`, declared by PR 1 and never shipped, loses `Language`
  (nothing reads it) and `References`' `cell` parameter, and its `ReferenceSlot` and `CycleAnchor` take the entry's
  `CodePosition` and `CodeRange`. Migration line, for an app that implemented its own assist (none known): drop
  `Language` and `cell`, and read the caret and the selection as code positions.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `spreadsheet-formulas`: four requirements ADDED, "Each reference is coloured in the entry and outlined on the grid",
  "Point mode writes a reference from the grid", "F4 cycles a reference's anchors" and "Function names complete and
  their arguments are hinted". Completion lists the names the calculator's `Display` writes, so it shows the culture's
  names once `the-catalogue-grows-and-speaks-the-culture` lands, whichever of the two lands first.
- `spreadsheet`: "An entry is in Enter mode or Edit mode" MODIFIED (Point mode, F2 from it, `Point` appended); "The
  sheet's surface offers and explains over its grid" ADDED.

## Impact

- **Vocabulary** (`eQuantic.UI.Primitives`): `SheetTheme.References` and `SheetTheme.ReferencesOf`; `ReferenceTones`,
  the one derivation of the tones, with `Color`'s internal OKLCH lightness and contrast; `SheetSurface.Options`,
  `OptionsOrigin`, `HighlightedOption` and `Notes`, as `CodeSurface`'s; their TypeScript twins (`sheet-theme.ts`
  carrying the resolved list, the theme bridge writing it, the sheet surface's node). `CodeSurface` and `Anchored` do
  not move: the formula bar's list is an `Anchored` listbox, whose combobox relation the vocabulary already has. `PublicAPI.Unshipped.feat-a-formula-is-written-with-help.txt` moves.
- **Engine** (`eQuantic.UI.Sheet`, runtime-provided): `SheetEditMode.Point = 2` (appended; `EnumValueAbiTests` grows
  one line); `ISheetEntryAssist` reshaped; `SheetController.EntryReferences` and `Pointed`; Point mode, F4 and the
  list's keys in `SheetKeymap` and `HandlePointer`. Its Unshipped file moves.
- **Package** `eQuantic.UI.Sheet.Formulas`: `FormulaEntryAssist` (internal) answered by `FormulaCalculator.Assist`;
  no public line moves.
- **Components** (`eQuantic.UI.Components`): the code editor's list and hint placement moves into `CodeOffers`
  (internal), shared with the spreadsheet family through `InternalsVisibleTo`, or public if the transpilation refuses
  the friend (`design.md` decision 1).
- **Family** (`eQuantic.UI.Spreadsheets`): `EntryLines` draws each reference's text in its tone; `Spreadsheet`
  outlines them, draws the pointed range and hands the list and the hint to its surface; `FormulaBar` draws them as
  `Anchored` followers under its field (`design.md` decision 2). No public line moves.
- **Realizers**: the web's `sheet-surface.ts` and Photon's realizer lower the sheet surface's options and notes with
  the code surface's lowering, moved into one shared function on each side; Photon's combobox finds a `CodeSurface`
  as its field, as it finds a `TextEntry`; the web's code surface states `aria-autocomplete` while an enclosing
  listbox is open. The server's `ThemeBridge` writes the resolved tones. **eqc, SDKs, templates**: unchanged.
- **Developer surface** (`developer-surface.baseline.txt`): unchanged.
- **Documentation**: the wiki's Formulas page (editing, Point mode, F4, completion and hints) and the Components page's
  spreadsheet section, in the five languages; `docs/SPREADSHEET-PLAN.md`; `docs/FLUTTER-PARITY.md`'s `RawAutocomplete`
  row (the sheet surface joins the code surface); a ledger entry under `docs/ledger/`.

## Principles

Follows: 4 (the list and the hint are the code editor's, moved into one place both use, never drawn twice), 5
(`References`, `Point`, `Options`: words that exist without the web), 6 (Flutter's `RawAutocomplete` row; the assist
is the controller's model, as a `TextField`'s formatters are `TextEditingController`'s companions; the outlines are
the third tree's overlay), 9 (the structural fix: the surface owns the door, so the list is heard and pressable, rather
than a mark that only looks like a list), 13 (the never-shipped assist reshaped, nothing kept beside it), 15 (marks
coloured from the theme slot). `DataPalette`'s "text never wears a series colour" holds: the text wears the sheet's own
tones derived from the series, not the series. Bends: `DataPalette`'s "never cycled" (a chart's rule; here each colour
is the colour of the text it outlines, `design.md` decision 4), and decision 6's "no realizer changes" (the list
needs the door).

## Delivery

One pull request, 13 points, carrying this change and archiving it before it merges (`openspec archive
a-formula-is-written-with-help --yes`). It lands after PR 1, in either order with PR 2 (merged) and PR 4. If it
outgrows one review, it splits after task group 5: the first part carries the vocabulary, the realizers' shared
lowering, the tones, the assist, the marks, Point mode and F4; the second the list and the hint over the grid and
under the formula bar, with the goldens.
