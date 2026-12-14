# Tasks

PR 3 of #989's four pull requests (design decision 9 of `a-sheet-calculates-its-formulas`), closing 7d (#2210). It
lands after PR 1, in either order with PR 2 and PR 4, and ends with the archive of this change. `design.md` is this
change's; read its decisions and its table of Excel behaviours before starting. Every test below is written first and
seen FAILING on the code before its task, and against the most plausible wrong fix (PROVING.md). Builds and suites
run through the host's lock wrapper, one at a time.

## 1. The vocabulary

- [x] 1.1 `SheetEditMode.Point`, appended after `Edit` (value 2); record it with `EQ_UPDATE_ENUM_VALUES=1` on
      `EnumValueAbiTests` and read the baseline's diff: one line added, none moved
- [x] 1.2 The instrument first: `ReferenceTonesTests` (Web.Tests, beside the palette audit) derives the tones of the
      default theme and of every theme the SDK ships (`PhotonTheme`, `MaterialTheme.FromSeed` over the samples'
      seeds) and FAILS on any leg (light, dark, more-light, more-dark) under 4.5:1 against its surface's same leg, or
      whose OKLCH hue moved more than 1 degree, naming the hue, the leg and the ratio; it pins design decision 4's
      table for `PhotonTheme` (`#eda100` → `#a16c00`, 4.51; dark `#008300` → `#23941f`, 4.52). Seen failing on the
      bare series first
- [x] 1.3 `ReferenceTones.Derive(hues, surface)` (its own file) with `Color`'s internal `ContrastWith` and
      `WithOklchLightness`: per leg, toward black above a surface luminance of 0.18 and toward white below, the
      largest in-gamut chroma at each lightness, a passing hue kept; `SheetTheme.References`
      (`IReadOnlyList<ColorToken>?`) and `SheetTheme.ReferencesOf(IAppTheme)`; 1.2 green
- [x] 1.4 The tones cross: `ThemeBridge` writes the resolved list as `sheet.references` for every theme (the `sheet`
      member present without a slot, its other members absent); `theme-bridge.ts` reads it; `sheet-theme.ts` gains
      `references` and a `referencesOf` that returns the bridged list and throws when it is missing;
      `ThemeSlotsTests` holds the JSON's tones equal to the C# ones; `ValueTwinHashTests` green. A test proves a theme
      with no slot still reads every other sheet colour as its default
- [x] 1.5 `SheetSurface.Options`, `OptionsOrigin`, `HighlightedOption` and `Notes`, with `CodeSurface`'s doc and meaning,
      and the sheet surface node's TypeScript twin
- [x] 1.6 `./scripts/public-api.sh update` for Primitives and Sheet; read the diff as the API review
- [x] 1.7 Check: `dotnet build` of the solution green; `EnumValueAbiTests`, `ReferenceTonesTests`, `ThemeSlotsTests`,
      `ValueTwinHashTests` and the runtime's `tsc` and theme-bridge vitest green; the dashboard's served page carries
      `sheet.references` in its theme JSON

## 2. The assist (engine seam and package)

- [x] 2.1 `ISheetEntryAssist` reshaped as design decision 3 says (`Language` goes, `References(text)`,
      `ReferenceSlot(text, CodePosition)`, `CycleAnchor(text, CodeRange)`); every call site and the Unshipped lines
      follow
- [x] 2.2 `FormulaEntryAssist` (internal, its own file) in `eQuantic.UI.Sheet.Formulas`, reading the CULTURE's dialect
      from the holding document's words and the tokenizer, never the parser: `References` (cells, ranges, whole columns
      and rows, same range same tint, order of first appearance, unfinished text), `ReferenceSlot`, `CycleAnchor` on
      CELL references (empty selection: the one at or before the caret, so a typed range cycles only the end at the
      caret; a selection: every one it touches takes the state following the first's; the changed ones answered
      selected);
      `FormulaCalculator.Assist` answers it. Tests first in `tests/eQuantic.UI.Native.Engine.Tests`
      (`FormulaEntryAssistTests`): every reference, slot and F4 scenario of the delta spec at the assist's level
- [x] 2.3 The completion provider (prefix, case aside, `IsIncomplete = true`, `Replacing` the whole name token,
      `InsertText` name + `(`, `SortText` the name, the app's own functions) and the signature provider (innermost call,
      the culture's separator, brackets, the repeating parameter EXPANDED by argument index with the leading and
      trailing `...` of design decision 7, active parameter, `RetriggerCharacters` the culture's separator). A test runs
      `=co` through the entry's real `CodeCompletion` session and pins the order it SHOWS (`CONCAT`, `CONCATENATE`,
      `COUNT`, `COUNTA`, `COUNTBLANK`, the first highlighted; the session fuzzy-ranks what it is given,
      `CodeCompletion.cs:450`), and `=um` opens nothing; a test pins `SUM`'s label at arguments 0 to 4
- [x] 2.4 Conformance: the assist's answers in .NET and in the twin, in `en-US`, `pt-PT`, `pt-BR` and `de-DE`
      (`FormulaEntryAssistConformanceTests`, on `FormulaTwinConformanceTests`'s pattern)
- [x] 2.5 Check: `FormulaEntryAssistTests` and the conformance class green on both sides; the formula package's cost
      (`TheFormulaPackageHasACostTests`) read, and its budget moved only with the reason written beside it

## 3. The controller: marks, Point mode, F4 and the list's keys

- [x] 3.1 `SheetController.EntryReferences` (computed once per entry text) and `Pointed`; the entry's two sessions take
      the assist's providers when the calculator is set; the controller listens to both sessions' `Changed` and calls
      `Refresh()`
- [x] 3.2 Point mode by key in `SheetKeymap.HandleEntry` (arrows, Shift, Ctrl/⌘; EVERY new point from the edited cell;
      Shift on the first arrow anchored at the edited cell; `_pointSpan` rewritten, reveal) and its exits (typed or composed text, the entry's own keys, F2 to Edit,
      `ToggleEditMode` as design decision 5 says)
- [x] 3.3 Point mode by pointer in `HandlePointer`: a press outside the editor with a slot writes instead of committing,
      in any mode, Edit included; a drag stretches with the auto-scroll, Shift+press stretches, a column header writes
      `F:F` and a row header `3:3`; no slot commits and selects the pressed cell, as today
- [x] 3.4 F4, and ⌘T under Apple's convention, as one entry edit, passing the entry's selection, or in Point mode the
      pointed reference's span (so a pointed range cycles whole), and leaving the changed references selected; claimed
      only while a claimed entry is edited, never at rest
- [x] 3.5 While the list shows, ↑, ↓, PageUp, PageDown, Tab and Escape go to the entry before the sheet's rules; Enter
      commits
- [x] 3.6 Tests first: `SheetFormulaEditingTests` (Native.Engine.Tests), every scenario of the three engine
      requirements, driven through `HandleKey`, `HandleText`, `SetComposition` and `HandlePointer` on a real
      `SheetController` with a `FormulaCalculator`; the existing mode scenarios of `spreadsheet` stay green
- [x] 3.7 The twins regenerated: `EQ_UPDATE_TRANSPILED=1` on `SharedComponentTranspilationTests` (Web.Tests), the diff
      read file by file
- [x] 3.8 Check, through the real doors: the same scenarios in the runtime's vitest through the web's door
      (`spreadsheet-text-door-web.spec.ts` for keys and composition, `spreadsheet-pointer-web.spec.ts` for presses and
      drags, `keydown` with flags and `pointerdown` with coordinates) and through Photon's host
      (`SpreadsheetTextDoorTests`, crossing a frame), including the composition inside a formula's text (`=B2&"あ"`,
      `B2` still in its tone)

## 4. The code editor's offers, shared

- [x] 4.1 MEASURE FIRST: a scratch call from `eQuantic.UI.Spreadsheets` to an internal of `eQuantic.UI.Components`
      with `[assembly: InternalsVisibleTo("eQuantic.UI.Spreadsheets")]` in a Components SOURCE file
      (`Properties/Friends.cs`): does the solution build, does `SharedComponentTranspilationTests` transpile it, and does
      an app's eqc bind it from `tools/source` (the local feed recipe of the wiki's BuildFlow page)? Write the answer
      into design.md's open question 1. If any refuses it, `CodeOffers` is public and the friend file is not written
- [x] 4.2 `CodeOffers` (its own file): the list's page, width and measure and the list's and notes' placement moved out
      of `CodeEditor.cs` (lines 815-910 today), which builds through it; nothing copied
- [x] 4.3 Check: the code editor's pins move by whitespace only (`EQ_UPDATE_TRANSPILED=1`, the diff read), the code
      editor's vitest (`code-surface` and completion specs) and its Photon tests green unchanged

## 5. The realizers: the sheet surface's options and notes

- [x] 5.1 Web: the code surface's lowering of `options` and `notes` (`code-surface.ts:158-220`) moved into one function
      both `code-surface.ts` and `sheet-surface.ts` call; the sheet's door gains `aria-autocomplete`, `aria-controls`
      and `aria-activedescendant` while options show, and a press on the list or a note stops before the sheet
- [x] 5.2 Photon: the realizer's and the semantics visitor's handling of `CodeSurface.Options` and `Notes` shared with
      `SheetSurface` the same way
- [x] 5.3 Tests first: the three scenarios of "The sheet's surface offers and explains over its grid", the web's in
      vitest (`sheet-surface-web.spec.ts`), Photon's in Native.Engine.Tests; the press scenario fails on today's code
      with a commit
- [x] 5.4 Photon: `ComboAnnouncement.FieldOf` finds a `CodeSurface` as an anchored listbox's field, as it finds a
      `TextEntry`; web: the code surface states `aria-autocomplete="list"` on its door while an enclosing `Anchored`
      listbox is open, and the door, a textarea, keeps its textbox role (design decision 2, points 1 and 2). Tests
      first: an `Anchored` listbox around a `CodeSurface`, its door naming the panel and pointing at the active option
      on the web with no role and no `aria-expanded` (both producers), and the active row announced on Photon; the
      `Select` and `TextEntry` combobox suites unchanged
- [x] 5.5 Check: the code surface's and the anchored panels' existing web and Photon suites green unchanged

## 6. The family draws it

- [x] 6.1 `EntryLines` takes the references and the palette's tones and draws each reference's span of a line in its
      tone (the line's `Text` in runs, `Spans`), the rest in `CellText`, in both views; the selection band and the
      composition's underline unchanged
- [x] 6.2 `Spreadsheet`: a mark per distinct referenced range, outlined solid in its tone, and the pointed range
      outlined DASHED in its tone by `DashedOutline` (internal, its own file: dash boxes along the part of the range in
      view, static), while a claimed entry is edited; a test that a pointed `A:A` builds the dashes of one viewport
      only; the list and the hint through `CodeOffers` into its `SheetSurface` while the cell's
      editor holds the caret, with the code face's metrics, the hint below the cell (`CodeOffers`' preferred note side,
      below for the sheet, above for the code editor, whose pins do not move)
- [x] 6.3 `FormulaBar` (through `EntryDecorator`): while the bar holds the caret, the `CodeOffers` list as the panel
      of an `Anchored` around the field (`PanelRole.Listbox`, `Open`, `ActiveIndex`, `At` the word's start), the hint
      as a second `Anchored` under the field, above it while a list shows, and the refused entry's message as today,
      nested around the one field (design decision 2). Tests first, on both targets: the three formula-bar scenarios
      of the delta spec ("opens over the grid", "a press on the formula bar's list" with the row lying over B3,
      "the formula bar's hint"), and, as proof rather than as a gate, that the list's whole page is drawn outside the
      field's clip (its bounds below the field's bottom edge, every row hit-testable)
- [x] 6.4 The twins regenerated (`EQ_UPDATE_TRANSPILED=1` on `SharedComponentTranspilationTests`), the diff read
- [x] 6.5 Check: the "coloured and outlined", "completion" and "hint" scenarios asserted on the built trees on both
      targets (`SpreadsheetFormulaEditingRenderTests` in Native.Engine.Tests, its vitest twin), each beside the same
      frame without the state (PROVING.md §8)

## 7. Goldens

- [x] 7.1 Photon's reference renderer: `SpreadsheetGoldenTests` gains `AFormulaWithThreeReferencesBeingEdited` (D5,
      `=A1+B2:C3+$A$1` typed: the cell's editor, the formula bar and the outlines, in light and in dark mode),
      `APointedRangeIsDashed` (C20, `=`, ↓, Shift+↓, Shift+→), `TheListAndTheHintOverTheGrid` (`=SUM(1,2,3,` and `=co` in
      the cell) and `TheFormulaBarsListOpenOverTheGrid` (`=co` typed in the bar, the list lying over the cells); each image with an assertion beside it that the references'
      text and outlines are the derived tones and the list's rows lie outside the bar's field
- [x] 7.2 Chromium: the same five screens, written once in the dashboard (`SheetGoldens`, drawn by `/sheet-goldens`, out
      of the navigation, set in a face whose advances are `ApproximateTextMeasurer`'s: `ApproximateFace`, pinned by
      `ApproximateFaceFileTests`), compared by `scripts/check-cross-target-goldens.cs` with their PNGs, the glyphs
      masked, and each text box with the box Photon laid it in (`Goldens/<scene>.text.txt`); the bounds measured on the
      first run and written
- [x] 7.3 Each golden looked at before it is committed; a golden changes only with a reviewed picture

## 8. Check against the real thing

- [x] 8.1 Chromium, the DefaultUIDashboard sample's `/sheet`: a formula built in Point mode with the arrows and with the
      mouse (a press, a drag and a column header), F4 cycled on a typed range and on a pointed one, `=co` completed with Tab in the cell and in the formula bar (a row of the
      bar's list pressed where it lies over a cell), the hint following the caret across arguments in both, and an
      input method's composition inside a formula's text (`=B2&"あ"`, macOS Japanese input), with a reader's view of both doors (the
      accessibility tree shows each list and its active option) and an axe pass over the page while the bar's list
      is open; the references' tones read from the computed styles in light and dark mode. The axe pass found the
      bar's door, a textarea, made a combobox and its list unnamed, both fixed here; what it found on the page with
      the list closed is #2319
- [x] 8.2 A PhotonDesktop window, the Spreadsheet section: the same, F4 as ⌘T, and the bar's list read from the
      accessibility tree a screen reader reads (the bar an AXComboBox, its rows in the tree); VoiceOver itself was not
      turned on, and its announcement of the highlighted row is held by `SheetSurfaceOffersTests`
- [x] 8.3 Excel for the web measured (2026-12-12) and folded in; the rows still marked "to measure in desktop Excel"
      (the list's keys, Ctrl/⌘+arrow in Point mode, the hint's switch point and its pt-PT separator, F4 then an arrow in
      Point mode, the list and the hint together) measured in desktop Excel when one is at hand, the design and the
      spec corrected where it differs

## 9. Documentation, surface, suites, archive

- [x] 9.1 The wiki, on a branch named `feat/a-formula-is-written-with-help`: Formulas (editing a formula: the marks,
      Point mode, F4 and ⌘T, completion and the hint in the cell and under the formula bar, `SheetTheme.References` and
      how the default tones are derived) and the spreadsheet's section, which lives on Lists and Data (the Components
      page only links to it), in English, Portuguese (pt-BR), Spanish, French and German, each section under the version mark of the
      release it ships in
- [x] 9.2 `docs/SPREADSHEET-PLAN.md` marks 7d delivered with what was measured; `docs/FLUTTER-PARITY.md`'s
      `RawAutocomplete` row names `SheetSurface` beside `CodeSurface`, and the formula bar's `Anchored` listbox as the
      follower for a field whose viewport would clip its list; one ledger entry,
      `docs/ledger/a-formula-is-written-with-help.md`, citing #2210 and #989
- [x] 9.3 The public surface: every `PublicAPI.Unshipped.feat-a-formula-is-written-with-help.txt` read as the API
      review; the developer surface unchanged (`DeveloperSurfaceContractTests` green with no regeneration)
- [x] 9.4 The full local suites, one at a time under the locks: the runtime, every test project and Conformance; the
      four samples build; `./scripts/check-openspec.sh` green
- [x] 9.5 Archive this change (`openspec archive a-formula-is-written-with-help --yes`) in this pull request, before it
      merges, and verify that `openspec/specs/spreadsheet-formulas` reads its four new requirements beside the ones
      already there and `openspec/specs/spreadsheet` the modified mode requirement and the surface's
