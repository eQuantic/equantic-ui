## Context

This change is PR 3 of #989 (7d, #2210). Its design is decision 6 of the archived
`2026-12-11-a-sheet-calculates-its-formulas/design.md` ("The editing experience, through the code engine"), which
this file does not restate. This file records what reading the code settled: the answer to that design's Open
Question 1, the places where decision 6 did not hold against the code or the palette, the engine's rules for Point
mode, F4, completion and the hint, and the Excel behaviours still to be measured.

What PR 1 left in the tree, read for this design:

- `ISheetEntryAssist` and `SheetReferenceMark` are declared (`src/eQuantic.UI.Sheet/Values/ISheetEntryAssist.cs`,
  `SheetReferenceMark.cs`), unshipped (`PublicAPI.Unshipped.feat-a-sheet-calculates-its-formulas.txt`), and
  `FormulaCalculator.Assist` answers `null` (`FormulaCalculator.cs:38`).
- The entry is a `CodeEditorController` over `SheetEntryLanguage` (`SheetController.cs:39`), whose completion and
  signature sessions exist and hold no providers. `NotACellsCommand` gives back the completion and signature chords
  (`SheetController.cs:1754-1759`).
- `SheetKeymap.HandleEntry` takes Enter, Tab, Escape and F2 first and, in Enter mode, every plain arrow (commit and
  move), before the entry sees a key (`SheetKeymap.cs:79-120`).
- A press on the grid outside the editor commits the entry (`CloseEntry`, `SheetController.cs:1842`); a press inside
  it is the entry's, in Edit mode (`:1828-1840`).
- Both hosts reach the engine through `ISheetSurfaceModel` only: the web's door (`sheet-surface.ts`, keys, text,
  composition and pointer) and Photon's host (`PhotonHost.SheetKey`, `PhotonHost.cs:1961`, and `BeginSheetEditing`,
  `:1277`). Every rule below lives in the engine, so both doors carry it with no host code (SPREADSHEET-PLAN.md §1,
  "the engine decides; the hosts report").

## Goals / Non-Goals

**Goals:** the four requirements of the delta spec (`spreadsheet-formulas`) and the modified mode requirement
(`spreadsheet`), on the web and on Photon, from one C# source.

**Non-Goals:**

- Excel's range finder (dragging a coloured outline or its corner to move or resize the reference it marks). A
  follow-up issue under #989's parent once this lands.
- Ctrl+Shift+A (argument names) and the Insert Function dialog.
- Documentation of each function in the list or the hint: the catalogue has no descriptions (`FormulaFunction`
  carries a name, parameters, a category); the hint shows the parameters only.
- Parameter names in the culture: 7g (PR 4) localises function names; whether it localises parameter names is that
  change's to say, and the hint shows whatever `FormulaParameter.Name` the catalogue holds.

## Which tree

Flutter's answer, `docs/FLUTTER-PARITY.md` row "`RawAutocomplete`" (line 122): the options are an overlay a
`CompositedTransformFollower` glues to the field, and the field names the highlighted option. The question has two
trees:

- the **third tree** (layout and paint): where the list, the hint and the outlines stand, in the grid's coordinates;
- the **semantic tree**: which door names the list and points at its highlighted option.

The assist itself is the controller's model, as a `TextField`'s `inputFormatters` are its `TextEditingController`'s
companions: no node of the first tree gains anything.

## Decisions

### 1. The archived design's open question answered: the code editor's list and hint are reused, through the surface that owns the door

**Can they be placed in the grid's coordinates?** Yes, as functions; no, as the code editor places them today.

Evidence that the drawing is coordinate-free:

- `CodeCompletionView.Place(metrics, Rect word, viewTop, viewBottom, viewLeft, viewWidth, wanted, width, …)`
  (`src/eQuantic.UI.Components/CodeCompletionView.cs:142`) and `CodeCompletionView.Build(context, completion,
  metrics, top, rows, width, above, …)` (`:183`) read no editor geometry: the editor hands them
  `editor.CaretRect(completion.Start)` and its view's extent (`CodeEditor.cs:849-852`).
- `CodeSignatureCard.Build(context, session, metrics, viewWidth)` (`CodeSignatureCard.cs:27`) and
  `CodeNoteBuilder.Place(Rect line, viewTop, viewBottom, viewLeft, viewWidth, …)` (`CodeNoteBuilder.cs:160`) the same
  (`CodeEditor.cs:904-906`).
- The sheet's entry already answers rectangles in the grid's coordinates: `CellEditorGrid` puts the entry on the cell
  editor's grid (`SheetController.cs:1515-1551`), so `Entry.CaretRect(…)` is a rectangle of the `SheetSurface`, whose
  coordinates are the table's (`Spreadsheet.cs:14-17`).

Evidence of what stops a straight reuse:

1. **Visibility.** All three are `internal` to `eQuantic.UI.Components` (`CodeCompletionView.cs:17`,
   `CodeSignatureCard.cs:20`, `CodeNoteBuilder.cs:18`), and the family is another assembly; no project in `src/`
   declares `InternalsVisibleTo` for a non-test assembly.
2. **State.** The list's page, its width that only grows and the measured list are fields of the `CodeEditor`
   component (`_listTop`, `_listColumns`, `_measured`, `CodeEditor.cs:836-868`), not of the views.
3. **The door.** The list's meaning to a reader and to the pointer belongs to the SURFACE, not to the picture:
   `CodeSurface.Options`, `OptionsOrigin`, `HighlightedOption` and `Notes` (`CodeSurface.cs:68-98`) are lowered by
   `code-surface.ts:185-220` into a `listbox` the door names (`aria-autocomplete`, `aria-controls`,
   `aria-activedescendant`) and whose presses stop before the code. `SheetSurface` has none of the four
   (`SheetSurface.cs:16-50`), and the sheet's door treats every press it does not recognise as the grid's:
   `notTheSheets` lets through only `button`, `[role="button"]` and `[data-eq-drag]` (`sheet-surface.ts:131-136`),
   and a completion row is `PressableRole.Option` (`CodeCompletionView.cs:267`). A list drawn as a table mark, as
   decision 6 implied, would be seen and not heard, and a press on it would reach `HandlePointer`, whose
   `CloseEntry` commits the formula half-typed.

**Decision.**

- `CodeOffers` (NEW, `internal sealed class` in `eQuantic.UI.Components`, its own file): the state and the placement
  the code editor holds today (lines 815-910 of `CodeEditor.cs`), moved, not copied. `CodeEditor` builds through it
  and so does the family; its output is `(VisualNode? Options, Point OptionsOrigin, int HighlightedOption,
  IReadOnlyList<Positioned> Notes)` for one editor, one metrics, one caret rectangle source and one view. The code
  editor's component pins move by whitespace only, or not at all.
- `eQuantic.UI.Components` declares `[assembly: InternalsVisibleTo("eQuantic.UI.Spreadsheets")]` in a SOURCE file
  (`Properties/Friends.cs`), never as a csproj item: the package ships its sources at `tools/source`, which is what an
  app's eqc binds, and an MSBuild-generated attribute would not be there. Whether the runtime's transpilation
  (`SharedComponentTranspilationTests`) and an app's eqc honour the friend is the FIRST thing task 4.1 measures; if
  either refuses it, `CodeOffers` becomes public in Components with its PublicAPI lines, and the friend file goes.
- `SheetSurface` (vocabulary) gains `Options`, `OptionsOrigin`, `HighlightedOption` and `Notes`, with
  `CodeSurface`'s exact meaning. Each realizer lowers them with the code it already has for `CodeSurface`, moved into
  one function both surfaces call (`lowerOffers` beside `code-surface.ts` on the web; the matching visitor method on
  Photon), never a second copy.
- The `Spreadsheet` draws the list and the hint while the CELL's editor holds the caret, through its `SheetSurface`,
  in the grid's coordinates; `CodeCompletionView.Place` keeps them inside the grid's viewport, as it keeps the code
  editor's inside its own. The `FormulaBar` draws the same `CodeOffers` output while IT holds the caret, as decision 2
  says.
- The metrics are the code face's (`CodeBlock.MetricsFor(context, SizeVariant.Small, false, 0)`): the list and the hint
  draw as they draw in the code editor, names in the code face. Excel draws its list in the interface's face; this
  is a look the family owns, named here so a reviewer can refuse it.

*Rejected: the family draws its own list and hint from the sessions.* A second drawing of the same two things,
which principle 4 forbids, and it would still need the surface to own the door.

*Rejected: the list as a `TableView` mark.* Unheard and unpressable, as shown above.

**What this costs decision 6:** "No realizer changes" does not hold. The reference tints and outlines need none;
the list and the hint do, and the change is a shared function, not new behaviour.

### 2. The formula bar's list and hint: an `Anchored` follower whose list is the door's (decided with Edgar, 2026-12-12)

When the FORMULA BAR holds the caret, its `CodeSurface` cannot hold the list: the bar is one line tall inside a box
that clips (`EntryDecorator.cs:70-81`, `Clip = true` around a horizontal `ScrollView`), and `FLUTTER-PARITY.md`'s
`RawAutocomplete` row names that price ("the list stays inside [the viewport], where an overlay would escape it").
Flutter's answer is the overlay a follower glues to the field, and the bar already escapes its clip that way for the
refused entry's message (`EntryDecorator.cs:96-102`, an `Anchored` whose anchor is the field).

**Decision.** While the bar holds the caret and a list or a hint shows, the bar draws them as `Anchored` followers of
the field, in the same `CodeOffers` output the grid draws (decision 1), never a second drawing:

- the LIST is the panel of an `Anchored` around the field with `PanelRole = AnchorPanelRole.Listbox`, `Open` while
  the completion shows, `ActiveIndex` its highlighted row on the page shown, and `At` the word's start on the field
  (`anchored-panels`, "A panel may open at a point of its anchor"), so its labels stand under what was typed;
- the HINT is the panel of a second `Anchored` (`PanelRole.None`), under the field while no list shows and above it
  while one does, the code editor's rule ("the other side of a list showing"); it is the card's own polite live
  region, as in the code editor;
- the refused entry's message keeps its `Anchored`; the three nest around the one field.

**The door's relation already has its pair, and it is `Anchored`'s.** Edgar's decision named a new pair on
`CodeSurface` for "an option list drawn outside it". Reading the tree found that pair already in the vocabulary and
on both producers: an `Anchored` with `PanelRole = Listbox` and `ActiveIndex` makes "the text control of a field the
anchor holds" the combobox, with `aria-controls` naming the panel and `aria-activedescendant` its active option
(`Anchored.cs:76-93`; `anchored-panels`, "The combobox is the element the keyboard is in"; lowered by
`containers.ts:1043-1065`, whose `textControlOf` finds any `input` or `textarea`, the `CodeSurface`'s door included).
The code editor's own Go To uses exactly this for its field's list (`CodeGoToView.cs:13-16`, `:73-78`). A second
pair on `CodeSurface` would be two mechanisms for one relation, so `CodeSurface` gains nothing, and the vocabulary
does not move for the bar. What does not hold yet, and this change fixes:

1. **Photon finds only a `TextEntry` as the combobox's field** (`ComboAnnouncement.FieldOf`,
   `ComboAnnouncement.cs:35-43`; read by `EmitVisitor.Containers.cs:116` and `SemanticsVisitor.Text.cs:79-80`).
   It widens to "the text control the anchor holds": a `TextEntry` or a `CodeSurface`, so Photon announces the
   highlighted row of the bar's list as it announces a `Select`'s.
2. **The web's door is a textarea, and stays one.** The anchored lowering gave any text control it finds
   `role="combobox"` and `aria-expanded`, and HTML allows a `textarea` no role but the textbox it is: the first design
   kept the combobox and dropped `aria-multiline`, and the axe pass of task 8.1 failed it (`aria-allowed-role`). So a
   `textarea` the anchored lowering finds keeps its role and takes no `aria-expanded`, which only a combobox takes; it
   has a popup listbox, controls the list while it shows and points at the active option, and the code surface's
   lowering states `aria-autocomplete="list"` on it while the list shows. That is what the cell's door says for its own
   list (`offers.ts`), so the two doors of one feature read alike; an `input` the lowering finds is still a combobox.
   The vitest of task 6.3 pins the door's attributes, and the axe pass in Chromium holds it.
3. **A press on a row is the list's.** The panel is a sibling of the field, outside both the bar's `CodeSurface` and
   the grid's `SheetSurface`, and it paints above the grid (Photon queues it as an overlay layer,
   `EmitVisitor.Containers.cs:177`): a press on a row reaches the row's `Pressable` (`CanRequestFocus = false`,
   `CodeCompletionView.cs:262-268`) and neither surface, and the bar keeps the keyboard. Proved, not assumed: task 6.3
   presses a row lying over a cell, on both targets, and asserts the entry is still open, its text accepted, and
   the grid's selection unmoved.

*Rejected: `CodeSurface.Options` inside the bar.* Clipped to the bar's one line.

*Rejected: a new pair on `CodeSurface`.* Its job is `Anchored`'s `PanelRole` and `ActiveIndex`, which both web
producers and Photon already lower; the two gaps above are the whole cost.

### 3. The assist, reshaped before anything implements it

`ISheetEntryAssist` (unshipped, so preview's rule applies without a `*REMOVED*` line):

| member | PR 1 declared | now | why |
|---|---|---|---|
| `Language` | `ICodeLanguage` | GOES | nothing reads it: `EntryLines` draws `Text`, never tokens (`EntryLines.cs:50-62`), and a formula's entry must pair nothing, which `SheetEntryLanguage` already does |
| `References` | `(string text, CellRef cell)` | `(string text)` | an A1 reference names its range whatever cell it is typed in; `cell` had no use |
| `ReferenceSlot` | `(string text, int offset) -> CodeRange?` | `(string text, CodePosition caret) -> CodeRange?` | the controller holds the caret as a `CodePosition`; the answer was already a `CodeRange` |
| `CycleAnchor` | `(string text, int offset) -> (string, int)` | `(string text, CodeRange selection) -> (string Text, CodeRange Selection)` | Excel's F4 over a selection cycles every reference in it, and in Point mode the pointed range whole (measured, decision 6) |
| `Completion`, `Signatures` | kept | kept | |

The package implements it as `FormulaEntryAssist` (internal, its own file), answered by `FormulaCalculator.Assist`
once a document holds the calculator (it reads the document's words for the culture's dialect). It reads the entry
in the CULTURE's form, the form the person types (`FormulaDialect.OfTheCulture`), and works on TOKENS, never on a
parse: an unfinished formula (`=SUM(A1,`) has no tree, and Excel colours and points while it is unfinished.

### 4. References and their marks

- A reference is a cell token, or two cell tokens around `:`, or a whole column or row (`A:A`, `1:3`), as the
  tokenizer reads them. Off-grid ones are not marked.
- `Tint` is an index from 0 in order of first appearance; the same RANGE gets the same index whatever its anchors
  (`A1` and `$A$1` share one, measured in Excel for the web). The component takes `References[tint % count]`: past
  the palette's length the colours cycle, as Excel's do. Excel cycles SEVEN colours, in this order: blue, red,
  purple, green, magenta, orange, teal (measured, Excel for the web, 2026-12-12); that is the reference for the look,
  and our count and order stay the theme's (eight series hues, blue, orange, aqua, yellow, magenta, green, violet,
  red), so an app's sheet and its charts agree. This BENDS `DataPalette`'s "never cycled" rule (`DataPalette.cs:13-15`), which is a
  chart's: here the identity is also carried by position, each mark under the text it outlines.
- **The outlines.** Every referenced range is outlined SOLID in its tone. The range being POINTED (Point mode) is
  outlined DASHED in its tone, as Excel draws it (measured); Excel's dashes march, ours stand still (a reduced-motion
  page would stop them anyway, and the vocabulary has no animated stroke). The vocabulary has no dashed border, so the
  dashes are a composition: `DashedOutline` (NEW, internal component of the family, its own file) draws the dashes as
  small boxes along the edges of the part of the range in view (its bounds from the controller's geometry, clipped to
  the viewport), so a pointed `A:A` costs the dashes of one screen, and neither realizer changes. Excel's square
  handles at a solid outline's corners belong to the range finder, a non-goal.
- `SheetController.EntryReferences` (NEW, public): the assist's answer for the entry's text, computed once per text
  and read by both views and the grid. Empty when nothing is edited, the text is not claimed, or there is no assist.

**The colour: Excel's look, in tones that pass (decided with Edgar, 2026-12-12).** Each reference's TEXT is drawn in
its tone in the cell's editor and the formula bar, as Excel draws it, and the grid outlines its range in the same
tone. The theme's series hues cannot be those tones as they are (WCAG 2 contrast, `dotnet fsi`, 2026-12-12, against
`PhotonTheme.Surface`, `#FFFFFF` / `#14181E`): `#eda100` is 2.17:1 on white, `#1baf7a` 2.82, `#e87ba4` 2.69,
`#eb6834` 3.20, `#e34948` 3.95, `#2a78d6` 4.42, and the dark `#008300` 3.37 on `#14181E`.

So the tones are DERIVED from the hues: each keeps its OKLCH hue, and only its lightness moves, toward black on a
surface whose WCAG relative luminance is above 0.18 and toward white on one below it (the side where 4.5:1 always
exists), until the 8-bit colour reaches 4.5:1 against the surface the entry is drawn on (the sheet slot's
`CellBackground`, else the theme's `Surface`); at a lightness where the hue's chroma leaves sRGB, the chroma is the
largest that fits. A hue that already passes is kept as it is. These are the sheet's own tones, not series colours,
so `DataPalette`'s "text never wears a series colour" (`DataPalette.cs:16-17`) is honoured, not bent.

Measured for the default theme with that derivation (`dotnet fsi`, the script of task 1.2's test, 2026-12-12):

| series hue (light / dark) | derived light tone, on `#FFFFFF` | derived dark tone, on `#14181E` |
|---|---|---|
| `#2a78d6` / `#3987e5` | `#2876d4`, 4.53 | `#3987e5` (kept), 4.89 |
| `#eb6834` / `#d95926` | `#cd4d10`, 4.50 | `#d95926` (kept), 4.59 |
| `#1baf7a` / `#199e70` | `#00875c`, 4.55 | `#199e70` (kept), 5.23 |
| `#eda100` / `#c98500` | `#a16c00`, 4.51 | `#c98500` (kept), 5.80 |
| `#e87ba4` / `#d55181` | `#bb537d`, 4.52 | `#d55181` (kept), 4.51 |
| `#008300` / `#008300` | `#008300` (kept), 4.95 | `#23941f`, 4.52 |
| `#4a3aa7` / `#9085e9` | `#4a3aa7` (kept), 8.56 | `#9085e9` (kept), 5.70 |
| `#e34948` / `#e66767` | `#d73d3e`, 4.54 | `#e66767` (kept), 5.51 |

**Where the derivation lives.** A `ColorToken` is a pair of concrete colours, light and dark, and a "More" pair beside
them (`ColorToken.cs:22-62`); a mode only PICKS a leg at render (`Resolve`). So both the hue and the surface are
concrete at theme time, leg by leg, and the derivation is one function there:

- `ReferenceTones` (NEW, `public static class` in `eQuantic.UI.Primitives/Theme`, its own file):
  `IReadOnlyList<ColorToken> Derive(IReadOnlyList<ColorToken> hues, ColorToken surface)`, each leg of each hue
  against the same leg of the surface (Light, Dark, MoreLight, MoreDark), at `MinimumTextContrast = 4.5`; with the
  OKLab conversion and the WCAG contrast it needs as internal members of `Color` (`Color.ContrastWith`,
  `Color.WithOklchLightness`), the first perceptual space in Primitives (the palette audit's OKLab lives in the
  tests, `PaletteAudit.cs:295`).
- `SheetTheme.References` (NEW, `IReadOnlyList<ColorToken>?`) stays the slot: a theme that names it is taken as it
  is, unchecked, as every slot member is.
- `SheetTheme.ReferencesOf(IAppTheme theme)` (NEW, public static): `theme.Sheet?.References ??
  ReferenceTones.Derive(theme.Data.Series, theme.Sheet?.CellBackground ?? theme.Surface)`. `SheetPalette.Of` reads
  it, so Photon and the server's own render run the C# function.
- **The browser computes nothing.** The page's theme is always `materializeTheme` over the server's JSON
  (`theme-bridge.ts:109`), so `ThemeBridge` writes the RESOLVED list as `sheet.references` for every theme, the
  `sheet` member present even for a theme with no slot (its other members absent, which reads as each default, as
  today). The hand-written `sheet-theme.ts` gains `references`, and its twin of `ReferencesOf` returns
  `theme.sheet.references`, failing loudly when the bridge did not write it; `ThemeSlotsTests` holds the JSON's list
  to the C# one, tone by tone.
- **The instrument that fails:** `ReferenceTonesTests` (Web.Tests, beside the palette audit) derives the default
  theme's tones and those of every theme the SDK ships (`PhotonTheme`, `MaterialTheme.FromSeed` over its sample
  seeds), and FAILS on any leg under 4.5:1 against its surface's same leg, naming the hue, the leg and the ratio;
  it also fails on a tone whose OKLCH hue moved more than 1 degree from its hue's (chroma clipping aside, at zero
  chroma, where hue has no meaning).

*Rejected: deriving in `SheetPalette.Of` on each target.* Twice, once per realizer, which is what a twin of a colour
computation drifts from.

*Rejected: a thin underline under ink-coloured text.* Considered first; Edgar chose Excel's look once the tones can
pass.

### 5. Point mode

`SheetEditMode.Point = 2`, appended (`EnumValueAbiTests`). The controller keeps the pointed range and where its text
stands in the entry (`_pointSpan`), and exposes `Pointed` (NEW, public, `SheetRange?`) for the grid to draw.

- **Entering it, by key.** In Enter mode, a claimed text, an assist, no completion list open, and
  `ReferenceSlot(text, caret)` not null: a plain arrow writes the reference of the cell one step from the EDITED cell
  (measured: B2, `=`, ↓ gives `=B3`; and `=SUM(1,2,3,`, ← writes the left neighbour's reference) at the slot, and the
  mode becomes Point. With Shift, the first arrow writes a range ANCHORED AT THE EDITED CELL and stretched to its
  neighbour (measured: D2, `=`, Shift+↓ gives `=D2:D3`). With Ctrl (⌘ on a Mac) the step is the data edge
  (`SheetMotion.DataEdge`; to measure in desktop Excel).
- **In Point mode**, an arrow moves the pointed cell and REWRITES the text at `_pointSpan`; Shift+arrow stretches it
  from its anchor to a range (`=B2` → `=B2:B3`); Ctrl+arrow moves by the data edge; the grid reveals the pointed cell
  as it reveals the active one. The written text is relative A1 (`B2`, `B2:B3`).
- **Leaving it.** Text typed or composed, Backspace, Delete, or any key the entry claims ends Point mode in Enter mode,
  the reference written staying; F2 goes to Edit mode, where the next arrow moves the caret and writes nothing
  (measured: `=D3`, F2, ↓); Enter, Tab and Escape do what they do in any mode. After `=B3:B4+`, the next arrow points
  again from the EDITED cell, never from the last pointed one (measured: ↓ gives `B3` again).
- **By the pointer.** While a claimed entry is edited in any mode with `ReferenceSlot` not null (or in Point mode), a
  press on a cell outside the editor writes that cell's reference at the slot instead of committing, and a drag
  stretches it to the range it covers, with the grid's auto-scroll; the mode becomes Point and the entry keeps the
  caret. This holds in Edit mode too (measured: `=D3+`, a press on F5 gives `=D3+F5`). A Shift+press stretches the
  pointed reference. Where there is no slot, a press commits and selects the pressed cell, as today (measured: `=5`,
  a press on F5). A press on a column header writes the whole column (measured: `=F:F`), and one on a row header the
  whole row (`3:3`, Excel's documented behaviour; not measured).
- **The formula bar.** The same rules read the entry's caret whichever view holds it. Excel for the web colours the
  references only in the cell's editor, not in its formula bar (measured); both are coloured here, as decided.

Today's `ToggleEditMode` (Enter ↔ Edit) becomes: Enter → Edit, Edit → Enter, Point → Edit (measured). In Enter mode
with the caret not at a slot an arrow commits and moves, and Shift+arrow commits and stretches the selection, as
today (measured).

### 6. F4

`SheetKeymap.HandleEntry` claims `F4` with no modifier on every convention and `⌘T` (`Command+T`) on Apple's, while
a claimed entry with an assist is edited, and applies `CycleAnchor(text, selection)` as ONE edit of the entry (its
own undo takes it back). At rest neither is claimed: Excel's F4 at rest repeats the last action (measured: "No further
actions to Redo"), which the sheet does not do yet, and ⌘T is left to the host.

The cycle, Excel's: `A1` → `$A$1` → `A$1` → `$A1` → `A1`. `CycleAnchor` acts on CELL references, the two ends of a
range being two of them (all measured in Excel for the web, 2026-12-12):

- **An empty selection** acts on the one cell reference the caret is in or right after, and only on it: in a TYPED
  range with the caret at its end, only the end at the caret cycles (`=A1:B2|` → `A1:$B$2` → `A1:B$2` → `A1:$B2` →
  `A1:B2`), in Enter mode and in Edit mode alike.
- **A selection** acts on every cell reference it touches, and each takes the state that FOLLOWS THE FIRST one's
  (`A1:$B$2` selected → `$A$1:$B$2`).
- **In Point mode** the controller passes the POINTED reference's span as the selection, so a pointed range cycles
  whole, by the rule above (`=C21:D22` → `=$C$21:$D$22`).
- **After it**, the references it changed are left SELECTED, so a repeated F4 acts on them again and typing replaces
  them (measured: `=A|1+B1`, F4, `X` gives `=X+B1`). In Point mode the pointed reference stays pointed; whether a
  following arrow keeps its anchors is to measure in desktop Excel.

### 7. Completion and the hint

- **The providers.** `Entry.Completion.Providers` and `Entry.SignatureHelp.Providers` hold the assist's two from the
  moment the calculator is set; both answer nothing for an unclaimed text, so a plain entry behaves as today.
- **Completion.** Asked where the caret ends a name token that stands where an operand may start. It answers the
  catalogue's names (as `Display` writes them: English until PR 4 localises them), those that START with what was
  typed, case aside, with `IsIncomplete = true` so it is asked again as the word changes. Excel lists by prefix only
  and alphabetically (measured: `=UM` opens no list; `=SU` lists SUBSTITUTE, SUBTOTAL, SUM, SUMIF, SUMIFS,
  SUMPRODUCT, SUMSQ, SUMX2MY2…). The session fuzzy-ranks what it is given (`CodeCompletion.cs:450`); since every
  answer is a prefix match, every score ties and `SortText` (the name) orders them alphabetically, which task 2.3
  pins. The first item is highlighted from the start, so Tab accepts it with no arrow (measured), which the session
  already does (`CodeCompletion.cs:479`). `Replacing` is the whole name token, so a dotted name (`STDEV.S`, PR 4) is replaced whole.
  `InsertText` is the name and `(`. Kind `Function`.
- **The hint.** Asked inside a call: the innermost call around the caret, its function's label with `<sep>` the
  culture's list separator and a space, optional parameters in brackets. A repeating parameter EXPANDS, numbered by
  the argument index, as Excel's does (measured: after `=SUM(1,2,3,` the card reads
  `SUM(..., [number4], [number5], ...)`, `[number4]` emphasised). The rule: while the caret's argument is one of the
  declared parameters, the label is the declared list and a trailing `...` (`SUM(number1, [number2], ...)`); past
  them, the earlier arguments elide into a leading `...`, then the current parameter, the next one, and a trailing
  `...`. Where Excel switches between the two forms (at `number3`) is inferred from the one measured point and to
  measure in desktop Excel. The active parameter is the one emphasised, in the accent colour as the code editor's
  card marks it. Excel's one-line description and its collapse button stay out: the catalogue has no descriptions.
  `RetriggerCharacters` is the culture's list separator.
- **Where they stand.** The hint stands BELOW the cell (measured), and below the formula bar when the bar holds the
  caret; while a list shows, the list stands below and the hint takes the other side (to measure in desktop Excel).
  Across, the hint's left stands under the name of the call it explains (`ISheetEntryAssist.CallStart`, handed to
  `CodeOffers` as the place the panel stands; the code editor hands none and keeps it at the caret), and in the bar
  both stand where the text they follow is drawn, the distance the bar's scroll view has slid taken off
  (`EntryDecorator` keeps it from `ScrollView.OnScrolled`, building again while one of them shows, as the code editor
  keeps its own). Both found by the check against the real thing in Chromium (2026-12-12).
- **A name written with its parenthesis opens its hint.** Accepting a completion whose text ends in a signature
  provider's trigger character asks for the hint as typing that character would (`CodeCompletion.Accept`), which is
  what VS Code's function completions do through `editor.action.triggerParameterHints` and what Excel does when Tab
  writes `SUM(`. Found by the same check: Tab wrote `=CONCATENATE(` with no hint.
  `CodeNoteBuilder.Place` puts a note above its line first (the code editor's rule), so `CodeOffers` takes the note's
  preferred side, above for the code editor and below for the sheet, a parameter of the one placement, not a second
  one.
- **Keys while a list shows.** `HandleEntry` hands ↑, ↓, PageUp, PageDown, Tab and Escape to the entry BEFORE its own
  rules while `Entry.Completion.IsOpen`: arrows move in the list (never Point, never commit), Tab accepts, Escape
  closes the list only. Enter commits the cell, as at any time. These are desktop Excel's documented keys; Excel for
  the web could not be driven through its list by synthetic keys, so they are to measure in desktop Excel.
- **Refresh.** The sessions answer asynchronously (`UiThread.Run`); the controller listens to both sessions' `Changed`
  and calls `Refresh()`, which both hosts already turn into a build.
- **The excluded chords.** `NotACellsCommand` keeps giving back `CompletionShow` and `SignatureHelpShow`: Excel has no
  ⌃Space for formulas.

### 8. Proof

- The engine: `SheetController` tests in `tests/eQuantic.UI.Native.Engine.Tests` (`SheetFormulaEditingTests`, new),
  every scenario of the delta spec, each driven through `HandleKey`, `HandleText`, `SetComposition` and
  `HandlePointer`.
- The twin: the same scenarios in the runtime's vitest through the web's door (`spreadsheet-text-door-web.spec.ts`,
  `spreadsheet-pointer-web.spec.ts`), keys as `keydown` with flags and presses as `pointerdown` with coordinates
  (PROVING.md §10), and through Photon's host (`SpreadsheetTextDoorTests`), crossing a frame.
- The assist in four cultures in the conformance suite (`FormulaTwinConformanceTests`'s pattern): `References`,
  `ReferenceSlot`, `CycleAnchor`, the completion's items and the hint's label and active parameter, .NET against the
  twin, in `en-US`, `pt-PT`, `pt-BR` and `de-DE`.
- The surfaces: the sheet's door names the list (`aria-controls`, `aria-activedescendant`) and a press on a row
  accepts it without committing the entry, on the web; Photon announces the row selected. The same for the formula
  bar's door over its `Anchored` list, and a press on a row lying over a cell, on both targets (decision 2).
- The tones: `ReferenceTonesTests`, the instrument that fails (decision 4).
- Goldens: Photon's reference renderer (`SpreadsheetGoldenTests`) and Chromium (`scripts/check-cross-target-goldens.cs`),
  a formula with three references being edited, and the formula bar's list open over the grid; with an assertion
  beside each image that the references' text and outlines are the derived tones (PROVING.md §8).

Measured for this design (`dotnet fsi`, .NET 10, 2026-12-12): `TextInfo.ListSeparator` is `,` in en-US and en-PT and
`;` in pt-PT, pt-BR, de-DE, fr-FR and es-ES; the decimal separator is `,` in en-PT, so `FormulaDialect` already turns
its list separator into `;`. The two contrast measurements of decision 4.

## Excel's behaviour: what is pinned and what is to measure

Excel for the web is Microsoft 365 in en-US, driven in Chrome on 2026-12-12.

| behaviour | this design | status |
|---|---|---|
| An arrow after `=`, an operator, `(` or the separator enters Point | yes (`=SUM(1,2,3,`, ← writes the left neighbour) | measured (Excel web) |
| The first point starts from the edited cell | yes (B2, `=`, ↓ gives `=B3`) | measured (Excel web) |
| Shift+arrow in Point mode stretches the range | yes (`=B3:B4`) | measured (Excel web) |
| A press writes a cell and a drag a range | yes | Excel's documented behaviour |
| Shift on the FIRST arrow | a range anchored at the edited cell (D2, `=`, Shift+↓ gives `=D2:D3`) | measured (Excel web) |
| Ctrl/⌘+arrow in Point mode | data edge | to measure in desktop Excel |
| After `=B3:B4+`, the next point starts from | the edited cell (↓ gives `B3`) | measured (Excel web) |
| F2 from Point | Edit; the next arrow writes nothing | measured (Excel web) |
| A press in Edit mode with the caret at a slot | writes the reference (`=D3+F5`) | measured (Excel web) |
| A press where there is no slot (`=5`, click F5) | commits and selects F5 | measured (Excel web) |
| A press on a column header | `=F:F` | measured (Excel web) |
| A press on a row header | `3:3` | Excel's documented behaviour |
| An arrow with the caret not at a slot | Enter mode commits and moves, Shift+arrow commits and stretches; Edit moves the caret | measured (Excel web) |
| F4 at rest | not claimed (Excel repeats or redoes) | measured (Excel web) |
| F4 on Windows, ⌘T (and fn+F4) on a Mac | yes | Excel's documented shortcuts |
| F4 on a typed range, caret at its end | only the end at the caret (`A1:$B$2`, `A1:B$2`, `A1:$B2`, `A1:B2`), Enter and Edit mode | measured (Excel web) |
| F4 with the caret at a reference's start (`=A1+\|B1`) | cycles nothing: the caret is neither in the reference nor right after it | to measure in desktop Excel |
| F4 on a pointed range | both ends as one (`=$C$21:$D$22`) | measured (Excel web) |
| F4 over a selection | every reference takes the state following the first's (`A1:$B$2` → `$A$1:$B$2`) | measured (Excel web) |
| After F4 | the cycled reference is selected (`=A|1+B1`, F4, `X` gives `=X+B1`) | measured (Excel web) |
| F4 in Point mode, then an arrow | the anchors kept or not | to measure in desktop Excel |
| Same range same colour, order of first appearance | yes; `A1` and `$A$1` share one | measured (Excel web) |
| How many colours before they repeat, and their order | Excel: 7, blue, red, purple, green, magenta, orange, teal; ours: the theme's 8 | measured (Excel web) |
| The pointed range's outline | dashed (Excel's marches; ours stands still) | measured (Excel web) |
| The other references' outlines | solid; Excel's corner handles left out (range finder) | measured (Excel web) |
| The formula bar's references coloured | yes here; Excel for the web colours only the cell's editor | measured (Excel web) |
| The list by prefix, alphabetical | yes (`=UM` opens nothing; `=SU`: SUBSTITUTE, SUBTOTAL, SUM, SUMIF…) | measured (Excel web) |
| The list's first item highlighted from the start | yes; Tab accepts it | measured (Excel web) |
| Tab writes `SUM(` | yes | Excel's documented behaviour |
| ↑ ↓ move in the list | yes | to measure in desktop Excel |
| Enter with the list open | commits the cell | to measure in desktop Excel |
| Escape with the list open closes only the list | yes | to measure in desktop Excel |
| The ScreenTip: current argument emphasised, optional in brackets | yes | measured (Excel web) |
| A repeating parameter expands | yes (`SUM(..., [number4], [number5], ...)`) | measured (Excel web); the switch point to measure in desktop Excel |
| The ScreenTip's separator is the culture's (`;` in pt-PT) | yes | to measure in desktop Excel |
| The ScreenTip stands below the cell | yes | measured (Excel web) |
| The list and the ScreenTip together | list below, hint on the other side | to measure in desktop Excel |

## Risks / Trade-offs

- [The friend assembly is not honoured by the runtime's transpilation or an app's eqc] → measured first (task 4.1);
  the fallback is a public `CodeOffers`.
- [Moving the offers out of `CodeEditor` shifts its transpiled pins] → the move is whitespace-only against the pins or
  it is wrong; the code editor's vitest and Photon suites run before anything else uses it.
- [Fuzzy ranking reorders prefix matches] → task 2.3 pins the order of `=SU`'s list; if a tie breaks otherwise, the
  provider's `SortText` is the fix, never a change to the session.
- [A public `ReferenceTones` in Primitives meets a guard that wants a TypeScript twin of every public vocabulary
  type] → the browser never calls it (decision 4); if a guard asks, the type is listed there with that reason, or
  it becomes internal and `SheetTheme.ReferencesOf` its only door.
- [A theme names a surface on which some hue has no 4.5:1 tone in gamut] → none exists: black passes against every
  surface of relative luminance from 0.175 up and white against every one up to 0.183, so the walk always ends; `ReferenceTonesTests` covers the
  shipped themes, and a brand theme's own tones are its slot's to name.
- [The bar's door is a `textarea`, which no ARIA role but its own fits] → decision 2, point 2: it stays a textbox
  that completes from its list, and an axe pass in Chromium holds it.

## Migration Plan

`ISheetEntryAssist` shipped in 0.3.0-preview.1, so its reshaping is a break of the contract surface, declared as
`*REMOVED*` lines beside the new members in the Sheet's per-branch API file and listed in the next release's notes. Its
only implementation is the package's, so an app that only passes `new FormulaCalculator()` meets nothing. An app that
implemented `ISheetCalculator` and answered `Assist` with its own (none in this repository) drops `Language`, drops
`References`' `cell`, and takes the caret and the selection as `CodePosition` and `CodeRange`.

## Open Questions

1. (engineer, task 4.1) Does `InternalsVisibleTo` declared in a source file reach the runtime's transpilation and an
   app's eqc? The answer decides whether `CodeOffers` is public.

   **Answered (2026-12-12): yes, and the friend is needed only by the C# build.** `dotnet build` of
   `eQuantic.UI.Spreadsheets` binds `CodeOffers`, `CodeBlock.CodeMetrics` and the views through
   `Properties/Friends.cs` (0 errors). The runtime's transpilation compiles Components, Charts, Spreadsheets and the
   engines as ONE compilation (`SharedComponentTranspilationTests.Transpile`, `CSharpCompilation.Create("SharedComponents",
   …)`), so an internal of one is reachable from another whatever the attribute says, and the twins regenerated with
   `Spreadsheet` and `FormulaBar` calling `CodeOffers` (`EQ_UPDATE_TRANSPILED=1`, 83 passed). An app's eqc parses the
   runtime-provided sources into the app's own compilation (`Sdk.targets`, `_EqcSourceDirs` holds Components' and
   Spreadsheets' `tools/source`), so it binds them the same way, and the attribute, parsed with them, is inert there.
   The local-feed pack of the wiki's BuildFlow recipe was not run: it clears every `equantic.*` package from the NuGet
   cache other sessions on the machine share. `CodeOffers` stays internal.
