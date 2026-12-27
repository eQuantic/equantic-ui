# Tasks

The five groups after the first are the five slices of `design.md`. Each is taken over by the change of its own
slice. A group's C# lands with its TypeScript twin in the same commits.

## 1. Measure what the design rests on

- [ ] 1.1 Pin, before any edit: the variant matrix, the transpiled pins and the goldens of `CodeBlock`,
      `CodeEditor`, `CodeDiff` and `Markdown`; what each says (role, name, state) on the web and in Photon's
      semantics; a caret's and a selection band's rectangles on both targets; `ThemeBridgeTests`; the census as cut.
- [ ] 1.2 A linked run of a `Markdown` in a browser and on Photon, under `PhotonTheme`: its colour and whether a
      line is under it, written into `design.md` beside "The start, measured".
- [ ] 1.3 That an interface cannot declare a property and a method of one name, compiled, so D1's member name
      stands on a measurement.
- [ ] 1.4 The inverse slab at Standard and More on both targets as cut, and each kind of the palette's dark leg
      against `#101418`.
- [ ] 1.5 Check: the pins of 1.1 are green on the branch as cut, on both targets.

## 2. A code block's frame, gutter, rows and marks (E1) (#3149)

- [ ] 2.1 `CodeTheme`, `CodeRowParts`, `CodeMarks` and `CodeGutterMarks` with `Merge` and `Default`;
      `IAppTheme.CodeSurfaces`, `OverriddenTheme`, `With(codeSurfaces:)`. The mirrors in `theme-slots.ts`, the
      bridge's pin read line by line, `ThemeSlotsTests`.
- [ ] 2.2 `CodeBlock.MetricsFor` resolves the container's padding into `CodeMetrics.Inset`; `ContentLeft` and
      `ContentTop` go; the block, the gutter, the editor's grid and the diff's read it.
- [ ] 2.3 `CodeBlock(style:)` and `CodeEditor(style:)`: the frame, the gutter, a row by its sets in D1's order, the
      marks by meaning, the gutter's markers, the fold's chevron and marker, the caption and the copy button, the
      caret's colour and the selection's. `InkFor`, `SelectionFor`, `SurfaceFor`, `FillerColor`,
      `DefaultColor` and `CodeHoverCard.SeverityColor` go.
- [ ] 2.4 `Inverse` laid over inside #1383's node in the dark mode; the seven half tokens and the four constants
      go, and `Default.Inverse` states them.
- [ ] 2.5 `PhotonTheme` answers the default; `MaterialTheme` says it states none.
- [ ] 2.6 `ComponentCatalog.Overrides`: a block with a caption, a copy button, each gutter kind, each decoration
      kind, an active line, a selection, a folded region and each kind of row. The lines of `CodeBlock` and the
      editor's frame regenerated, each remaining one `kept:`; two `kept:` lines leave the customization baseline;
      a source test each.
- [ ] 2.7 Proof: the matrix's files byte for byte; a caret and a band move with a container's inset together, on
      both targets; the inverse slab at Standard and More with a mark and a marker stepping up; the block in an
      email; the surface's role, name and keys unchanged.

## 3. A diff (E2) (#3150)

- [ ] 3.1 `CodeDiffTheme` and `CodeTheme.Diff`; `Added`, `Removed` and `Filler` read by the diff and by a block
      handed diff rows. `CodeDiff.WordAlpha` goes. The mirrors and the bridge's pin.
- [ ] 3.2 `CodeDiff(style:)`: the divider, the toolbar's title and counts, the buttons' `style:`.
- [ ] 3.3 `DesignTokenTests` holds a changed word's text at 4.5 to 1 against `Default`, in every bundled theme, in
      both modes, at both contrast levels.
- [ ] 3.4 The census draws a diff side by side and inline; its 29 lines regenerated; the last `kept:` line leaves
      the customization baseline; a source test.
- [ ] 3.5 Proof: the matrix's file byte for byte; a theme that states `Added.LineNumber` washes the number's cell
      on both targets; the diff's keys and what it says unchanged.

## 4. The views over the code (E3) (#3152)

- [ ] 4.1 `CodeListTheme`, `CodeOptionParts`, `CodeNoteTheme`, `CodeFindTheme`, `CodeRenameTheme` with `Merge`.
      The mirrors and the bridge's pin.
- [ ] 4.2 One builder of a panel and of an entry, read by the completion list and the go-to list; `WidthOf`,
      `HeightOf`, `LabelInset` and the note's chrome take the resolved looks; `Highlighted` over `Rest`.
- [ ] 4.3 The find bar, the go-to field and the rename field hand `Field` as their inputs' `style:`, and the
      buttons theirs; `Enter` and `Exit` where #2575's primitive is on `main`.
- [ ] 4.4 The census draws an editor with each view open; the remaining lines of `CodeEditor` regenerated; a
      source test per view.
- [ ] 4.5 Proof: the matrix's file byte for byte; a list that stands where its labels line up with the typed word
      under a slot whose row states another padding, on both targets; the listbox's keys, the highlighted option
      and what a note says unchanged.

## 5. A rendered document (M1) (#3153)

- [ ] 5.1 `RunStyle` with `Merge` and `ApplyTo`; `MarkdownTheme` as D6 states it, with `Merge` and `Default`; the
      29 members go. The mirrors, the bridge's pin, `PhotonTheme`.
- [ ] 5.2 `Markdown`: each element from its part, a run from its `RunStyle`, the rules and the fences from the
      slots they lay over. A link takes `Link.Foreground`.
- [ ] 5.3 `ComponentCatalog.Overrides`: a document with every element. The 26 lines that say a member moves
      nothing regenerated to none; a source test.
- [ ] 5.4 Proof: the goldens of a document on both targets, moved only where a link is, with the reason beside
      them; a heading's level and a link's stop unchanged; the document in an email.

## 6. A run's line and the fill behind it (T1) (#3148)

- [ ] 6.1 `TextDecoration`; `TypeStyle.Decoration`, `ContentStyle.Decoration`, `PartStyle.Decoration` and the
      mirror test; `TextRun.Decoration`, `.Background`, `.BackgroundRadius`, `.Inset`; `RunStyle`'s four members.
      The twins and `EnumValueAbiTests`.
- [ ] 6.2 The web: the four properties on a text and on a run. Email: the same inline.
- [ ] 6.3 Photon: a line at the face's own position and thickness per fragment; a fill behind each fragment of a
      run; the inset as advances at the run's two ends.
- [ ] 6.4 Proof: `StyleCoverageSuite` green with the new member; a run's rectangles equal on both targets, on one
      line and wrapped; a golden of an inline code of 85% on a fill with an inset of 0.2em and 0.4em beside the
      numbers; a text copied from the page is the words alone.

## 7. The documents, in each slice

- [ ] 7.1 The wiki's Code Editor, Components and Fields and Styles pages in five languages, each section under the
      mark of the release it ships in; the Upgrading entry for the lines of `design.md`.
- [ ] 7.2 The ledger entry under `docs/ledger/`, citing the slice's issue; `docs/design/tokens.json`; the served
      runtime's delta; the company site's `src/` searched for `MarkdownTheme`, `CodeBlock` and `CodeEditor`.
- [ ] 7.3 The plan (`docs/design-systems/2452-…`): slice 14's row and paragraph.
- [ ] 7.4 Check: `./scripts/check-openspec.sh`.
