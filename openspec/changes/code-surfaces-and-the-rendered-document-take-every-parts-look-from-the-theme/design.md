# Design: the code surfaces and the rendered document take every part's look from the theme

Issue #2576, slice 14 of #2452's plan. Written on 2026-12-27 against the branch
`feat/code-surfaces-charts-and-diagrams-take-every-parts-look-from-the-theme` at `f7c81da17`, whose tree holds every
slice built so far (the part look, the brush, the shadows, the four-sided border and its cutout, the sizes, a field's
parts, the icon button, the chip, the selection controls, a motion per channel), with #815, #813, #2573, #2574 and
#2575 read as designed. Nothing was built and no suite was run: every claim about the tree names its file, every
claim about another system names its page under "Sources", each read on 2026-12-27, and what nobody read or measured
is marked so.

## Prior art

### Flutter (read: `TextSelectionThemeData`, `TextField.cursorWidth`, `TextStyle`, `MarkdownStyleSheet`)

- **Flutter has no code block, code editor or diff in the framework.** What it states for an entry's marks is
  `TextSelectionThemeData`, three colours: `cursorColor` ("The color of the cursor in the text field"),
  `selectionColor` and `selectionHandleColor`. A caret's width is a parameter of the widget, never of the theme
  (`cursorWidth`: "How thick the cursor will be. Defaults to 2.0").
- **A run's fill and its line are members of its style**: `TextStyle.backgroundColor` ("The color to use as the
  background for the text"), `decoration` ("The decorations to paint near the text (e.g., an underline)"),
  `decorationColor`, `decorationStyle` and `decorationThickness`.
- **A rendered document is `MarkdownStyleSheet`** (the Flutter team's `flutter_markdown`, which its page now marks
  "discontinued and replaced by flutter_markdown_plus"): a `TextStyle` per element (`a`, `p`, `code`, `h1` to `h6`,
  `em`, `strong`, `del`, `blockquote`, `listBullet`, `tableHead`, `tableBody`), a padding per block (`pPadding`,
  `h1Padding`…, `blockquotePadding`, `codeblockPadding`, `tableCellsPadding`), a `Decoration` behind a quote, a code
  block, a rule and the table's cells, `blockSpacing`, `listIndent` and `tableBorder`, built from the theme above it
  by `fromTheme`.

What it costs: an element's look is spread over as many as three members (`h1` and `h1Padding`; `blockquote`,
`blockquotePadding` and `blockquoteDecoration`), a link's hover and a heading's rule have no member, and nothing
fails when the widget writes a colour its sheet cannot reach. What this design does better: an element is one part,
a run's look is one value, and the census draws a document with every element.

### Jetpack Compose's Material 3, SwiftUI, .NET MAUI and Blazor

- **Material 3 states no code surface, no rendered document.** Compose's token folder was listed through GitHub's
  API: of the names read (to `MeasurementTokens.kt`; the answer was cut there) none is a code block, an editor, a
  diff or a document, and `MaterialTheme.cs` already says so ("It specifies no … rendered document").
- **Apple** publishes no value; SwiftUI's `TextEditor` was not read.
- **MAUI's `Editor`** "allows you to enter and edit multiple lines of text" and states `TextColor`,
  `PlaceholderColor`, `FontFamily`, `FontSize`, `FontAttributes`, `CharacterSpacing` and `TextTransform`: no caret
  colour, no selection colour, no gutter, no syntax colour.
- **Blazor** has no code surface of its own; Fluent UI Blazor's was not read.

So the authors of a code surface are elsewhere, and three were read from their own files.

### The systems that state a code surface

| System | The surface and a row | Marks | A diff | The views over the code | A document | Read in |
|---|---|---|---|---|---|---|
| VS Code (its theme colour reference) | `editor.background`, `.foreground`; `editorGutter.background`; `editorLineNumber.foreground` and `.activeForeground`; `editor.lineHighlightBackground` and `.lineHighlightBorder`; `editorCursor.foreground` | selection (`editor.selectionBackground`, `.inactiveSelectionBackground`, `.selectionForeground` "for high contrast"); find (`.findMatchBackground`, `.findMatchHighlightBackground`, `.findMatchBorder`); the symbol at the caret, read and written (`.wordHighlightBackground`, `.wordHighlightStrongBackground`); `editorBracketMatch.background` and `.border`; a previewed range (`.rangeHighlightBackground`); a snippet's stops; `editorError`, `editorWarning`, `editorInfo`, `editorHint` `.foreground`; `editorLink.activeForeground`; gutter marks (`editorGutter.addedBackground`, `.modifiedBackground`, `.deletedBackground`, `.foldingControlForeground`); `debugIcon.breakpointForeground` | `diffEditor.insertedLineBackground`, `.removedLineBackground`, `.insertedTextBackground`, `.removedTextBackground`; `diffEditorGutter.insertedLineBackground`, `.removedLineBackground`; `diffEditor.border` "between the two editors"; `.diagonalFill`; `.unchangedRegionBackground` | groups of their own, none the menu's: `editorSuggestWidget.background`, `.border`, `.foreground`, `.highlightForeground`, `.focusHighlightForeground`, `.selectedBackground`, `.selectedForeground`; `editorHoverWidget.background`, `.border`, `.foreground`, `.statusBarBackground`; `editorWidget.*` for find and replace ("shown in front of the editor content") | not on the part read | the page, in two reads |
| GitHub Primer (`primer/primitives`, `primer/css`) | `codeMirror.bgColor`, `.fgColor`, `.gutters.bgColor`, `.lineNumber.fgColor`, `.cursor.fgColor`, `.selection.bgColor`, `.activeline.bgColor` (`bgColor.neutral.muted`), `.matchingBracket.fgColor`, eight `.syntax.fgColor` | `prettylights.syntax`, 30 tokens | `diffBlob`: for an addition and a deletion, each of `Line`, `Word` and `Num` states a `bgColor` AND a `fgColor`; `hunkLine`; `hunkNum` with `rest` and `hover`; `emptyLine` and `emptyNum`; `expander.iconColor` | none read | inline `code`: `padding: 0.2em 0.4em`, `font-size: 85%`, `background-color: var(--bgColor-neutral-muted)`, a corner radius; `pre`: `padding: var(--base-size-16)`, `font-size: 85%`, `line-height: 1.45`, `background-color: var(--bgColor-muted)`; blocks 16 apart; a quote `padding: 0 1em` in `fgColor-muted` behind a `0.25em` rule; a rule `margin: 24px 0` | `component/codeMirror.json5`, `component/diffBlob.json5`, `functional/color/syntax.json5`, `src/markdown/code.scss`, `markdown-body.scss` |
| Carbon (`_code-snippet.scss`) | inline, single line and multi-line snippets on `$layer` in `$text-primary`, set in the type style `code-01`; the multi-line's padding `$spacing-05` | hover `$layer-hover`, pressed `$layer-active`, focus a 1px `$focus` border, disabled `$text-disabled` | none | a copy button on `$layer` with its three states; a "show more" button of 32 in `body-compact-01`; a fade where the code overflows | the inline snippet: a 4px corner, `padding: 0 $spacing-03` | the file |

What the table decides:

1. **A code surface is a frame, a gutter and rows, and a row has conditions**: the caret's, an added one, a removed
   one, one that shows no line, one that stands for hidden lines. Primer states the row's fill, its ink AND its
   number's cell for each.
2. **A mark is a look by what it means**, never a colour by how it is drawn: a find match, the current one, a symbol
   read, a symbol written, a bracket, a problem by severity.
3. **The views over the code are groups of their own.** VS Code states the suggestion list, the hover and the find
   widget each apart from its menus and lists, and so does every row of this table that has one.
4. **A caret's colour is the theme's; its width and its blink are not.** VS Code's reference lists
   `editorCursor.foreground` and no width; Flutter's theme has `cursorColor` and the width is the widget's.
5. **Inline code has a fill, an inset and a corner in every author read** (Primer, Carbon), and Flutter's `code`
   style a `backgroundColor`. The vocabulary's `TextRun` cannot say one.

## The start, measured

- **Three components and seven views, one palette, no slot.** `CatalogCustomizationTests` keeps `CodeBlock`,
  `CodeDiff` and `CodeEditor` as "a code surface's look is the theme's code palette (IAppTheme.Code), which no slot
  record carries" (`tests/eQuantic.UI.Web.Tests/Coverage/catalog-customization/code-and-documents.baseline.txt`).
  The census lists 97 looks no slot moves: `CodeBlock` 27, `CodeDiff` 29, `CodeEditor` 41
  (`tests/eQuantic.UI.Native.Engine.Tests/Coverage/catalog-look/code-and-documents.baseline.txt`; the census is in
  the native engine's tests, not the web's).
- **The component draws almost everything, and the realizers one mark.** The active line, the matches, the
  selection's bands, the outlines, the waves, the gutter, the fold chevrons, the completion list and the cards are
  nodes `CodeBlock`, `CodeEditor` and their views build ("only the caret, which must blink, is left to the realizer",
  `CodeBlock.cs`). A realizer paints the rectangles `ICodeSurfaceModel.Carets` answers, in
  `CodeSurface.CaretColor`, which the editor already hands (`CodeEditor.cs`: `CaretColor = CodeBlock.InkFor(…)`);
  read by `code-surface.ts`, `WebLoweringVisitor.Text.cs` and `EmitVisitor.Text.cs`, each falling back to
  `theme.TextPrimary`. The caret's width is the engine's (`CodeEditorController.CaretWidth = 2`), and its blink the
  node's (`CodeSurface.CaretBlinkMs = 500`, a CSS animation on the web and the host's clock on Photon).
- **The engine reads the frame's inset as geometry.** `CodeMetrics.ContentLeft` and `.ContentTop` are `Space.S3`,
  and the editor hands them to the grid that places every caret and every band (`CodeEditor.cs`: `new
  CodeGrid(new Point(metrics.ContentLeft, metrics.ContentTop), …)`), as `CodeDiff` does. A view's size is
  arithmetic over the same numbers (`CodeCompletionView.WidthOf`, `.HeightOf`, `.LabelInset`;
  `CodeNoteBuilder`'s `Across` and `Down`), since the surface places it (`CodeSurface.OptionsOrigin`, `Notes`).
- **The inverse slab is four fixed colours and seven half tokens**: `CodeSlab`, `CodeInk`, `CodeInkMuted` and
  `CodeSlabActive`, one leg each, and `new ColorToken(x.Dark, x.Dark)` seven times in `CodeBlock.cs` (the plan
  counted six). #1383 gives the subtree its mode; this design gives the four colours a place.
- **A mark's colour is decided by how it is drawn**: `CodeBlock.DefaultColor(CodeDecorationKind)`. The editor then
  names a colour for each meaning itself (`CodeEditor.Marks`: `Colors(Variant.Info).Subtle` for a previewed range
  and for a snippet's stops, `Colors(Variant.Primary).Base` for a definition's link), and `CodeDiff` writes a
  public constant for a changed word's wash (`WordAlpha = 0.2f`).
- **The views are a panel written four times**: `theme.Surface`, `Shape(ShapeScale.Medium)`, a 1dp `theme.Border`
  and elevation 2 in `CodeCompletionView`, `CodeGoToView`, `CodeNoteBuilder` and `CodeFindBar`; a list's row twice
  (the keyboard's on `Colors(Variant.Primary).Subtle` under `OnSubtle`, a hovered one on `SurfaceSubtle`, the
  matched letters in `Colors(Variant.Primary).Base`).
- **`MarkdownTheme` holds 29 loose members, and the census sees a paragraph.** 26 of them are listed as moving
  nothing, "in no cell the census draws": the catalog builds a `Markdown` from one plausible string. The component
  still writes a strong run's weight (`FontWeight.Bold`), and a table's rules are `Divider`s of the list's slot.
- **A link in a document takes no colour from the theme, on either target** (read in the source, not measured in a
  browser). `Markdown.Paragraph` gives a linked run a `Destination` and no colour; the web lowers it to a bare `<a>`
  (`WebLoweringVisitor.Text.cs`), and no rule of the SDK's styles an `a` that has no class
  (`--eq-color-link` is read by the status page alone, in `boot.ts`), so it is the browser's own blue and underline;
  Photon draws it in the paragraph's ink. `IAppTheme.LinkColor` reaches neither.
- **`Mermaid` is a component of the catalog**, in `eQuantic.UI.Components`, and both baselines file it under
  `code-and-documents`. The census never draws a diagram: the plausible string is no graph, so `Mermaid` answers a
  `CodeBlock` and its looks are counted as that block's. Its design is #2577's change, which gives it a slot of the
  theme for the reasons written there.
- **The apps.** Cura renders its legal documents with `Markdown(document.Markdown)`; eQuantic.Auth's site draws its
  documentation with `new CodeBlock(…) { ShowLineNumbers = true, Inverse = true }` and `new Mermaid(…)`. None states
  a member of `MarkdownTheme`, none overrides `Code(kind)`, and none reads `CodeBlock.InkFor`, `.SelectionFor`,
  `.SurfaceFor`, `FillerColor` or `CodeDiff.WordAlpha` (searched on 2026-12-27 in the five apps).

## Decisions

### D1. The slot: `CodeTheme`, beside the palette

```csharp
public interface IAppTheme
{
    ColorToken Code(CodeTokenKind kind);          // the palette, unchanged
    CodeTheme? CodeSurfaces => null;              // the slot of CodeBlock, CodeEditor, CodeDiff and their views
}
public sealed record CodeTheme
{
    // The frame
    public PartStyle? Container { get; init; }    // the slab: fill, corners, border, elevation; its Padding is the inset around the code
    public PartStyle? Gutter { get; init; }       // the numbers' column: fill, a rule on its end side, the room after the numbers
    public PartStyle? Caption { get; init; }      // the caption in the corner: ink, type, and the corner's inset
    public IconButtonTheme? Copy { get; init; }   // the copy button's `style:`
    public Space? CornerGap { get; init; }

    // A row, at rest and under each condition
    public CodeRowParts? Rest { get; init; }
    public CodeRowParts? Active { get; init; }    // laid over each row a caret stands on
    public CodeRowParts? Added { get; init; }     // laid over a row a diff added
    public CodeRowParts? Removed { get; init; }   // laid over a row a diff removed
    public CodeRowParts? Filler { get; init; }    // laid over a row that shows no line
    public CodeRowParts? Folded { get; init; }    // laid over a row that stands for hidden lines
    public SizeStyles? Sizes { get; init; }       // laid over Rest.Line by the block's Size

    // What is marked on the code
    public CodeMarks? Marks { get; init; }
    public CodeGutterMarks? GutterMarkers { get; init; }
    public PartStyle? FoldChevron { get; init; }  // the chevron beside a region's first line
    public PartStyle? FoldMarker { get; init; }   // what a folded header shows after its text
    public ThemeColor? Caret { get; init; }
    public ThemeColor? Selection { get; init; }   // the bands under selected code
    public ThemeColor? OnSelection { get; init; } // the ink selected code takes, or none for its own

    // The surface drawn inverse, and a diff's own
    public CodeTheme? Inverse { get; init; }      // laid over this slot where a surface is drawn inverse
    public CodeDiffTheme? Diff { get; init; }     // D4

    // The views over the code (D5)
    public CodeListTheme? Completion { get; init; }
    public CodeListTheme? GoTo { get; init; }
    public CodeNoteTheme? Note { get; init; }
    public CodeFindTheme? Find { get; init; }
    public CodeRenameTheme? Rename { get; init; }

    public static CodeTheme Default { get; }
    public static CodeTheme? Merge(CodeTheme? under, CodeTheme? over);
}
public sealed record CodeRowParts { PartStyle? Line, LineNumber, Word; }
```

- **The member is `CodeSurfaces`, since `Code` is taken.** The issue asks for "a `Code` slot beside the palette",
  and the palette is the method `Code(CodeTokenKind)`: a type cannot declare a property and a method of one name
  (C#'s rule for members of a class or an interface; not compiled here, where no build may run). The record is
  `CodeTheme`, the member `CodeSurfaces`, the issue's own word for the three, and the parameter
  `With(codeSurfaces:)`. The alternative is under "Open".
- **`Line`** is the row behind a line of code: its fill, the code's ink (what `IAppTheme.Code(Plain)` does not
  colour) and the code's type. `LineNumber` is the number's cell in the gutter, with its own fill, ink and type, as
  Primer's `Num` is. `Word` is a run inside the row that the condition marks: a changed word in a diff.
- **The code's type.** Where no layer states `Line.Type`, it is what the block computes today: the size the control
  ladder's look states for the block's `Size` (`ControlMetrics.Container`), in the code face, regular, growing to
  1.3. A layer that states `Type` states it for every size, and one that wants a type per size states `Sizes`, the
  table #2570 built. A row is as tall as `Line.Height` where a layer states one, else the type's line box times
  `1.15`, which `Default` keeps as the number it is today (`Rest.Line` states no height).
- **A condition is a set laid over, in one order**: `Rest`, then `Added` or `Removed`, then `Filler` or `Folded`,
  then `Active`. So the caret's line in an added row is the active look over the added one, as VS Code's line
  highlight lies over its inserted line.
- **`Folded`'s row is a control** where a press opens it, so its hover is `Folded.Line.Hover`, which is Primer's
  `hunkNum.bgColor.hover`.
- **The engine's inset is the container's padding, resolved once.** `CodeBlock.MetricsFor` resolves
  `Container.Padding` against the theme's spacing scale into `CodeMetrics` (which gains `Inset`, an `EdgeInsets` of
  dp, where it has two properties that answer `Space.S3`), and the block, the gutter, the editor's grid, the diff's
  two grids and every view read those numbers. One resolution, one grid, as the file already insists for the line
  height.
- **`Selection` and `OnSelection`** default to the theme's own (`ColorRole.Selection`; `IAppTheme.OnSelection`,
  which has no role since it may be none). A surface whose selection is not the document's states its own, as
  Primer's `codeMirror.selection.bgColor` is not its page's.
- **`Caret`** is the colour the editor hands `CodeSurface.CaretColor`, where it asks `CodeBlock.InkFor` today. The
  caret's width and blink stay the engine's and the node's, as no author read states either in a theme (table,
  point 4). A language whose caret is another shape is weighed under "Open".
- **What goes.** `CodeBlock.InkFor`, `.SelectionFor` and `.SurfaceFor` (public, there for the editor to ask) and
  `CodeBlock.FillerColor`: the editor and the diff hand the block its resolved slot instead. `CodeMetrics`'
  `ContentLeft` and `ContentTop`. The seven half tokens and the four fixed colours, which become `Default.Inverse`.

### D2. The inverse slab is a set laid over, in a subtree drawn dark

`Inverse` is a whole `CodeTheme` laid over the slot where a block, an editor or a diff is built with
`Inverse = true`, and the surface is drawn inside the node #1383 adds, in the dark mode. So every token below it
resolves its dark leg at the person's contrast: the palette, the gutter markers, the marks, the selection. That is
what the seven half tokens did by hand and lost the contrast legs doing.

`Default.Inverse` states what the four constants state: the container on `#101418`, the line's ink `#C9D4DE`, the
muted parts (the numbers, the caption, the chevrons, a filler's label) `#7C8A99`, and `Active.Line` on `#1B222B`.
They are tokens of one colour, written once, in the slot, where a theme replaces them: Material's would be its own
dark scheme's `SurfaceContainerHighest` and `OnSurface`, read as roles, and it states none since Material has no
code figure.

A whole slot, not a set of rows, because the inverse surface's views, its marks and its selection are the theme's to
state too. `Inverse.Inverse` is not read.

### D3. A mark is a look by what it means

```csharp
public sealed record CodeMarks
{
    // What a decoration of a kind is drawn with when it names no colour: the app's own (CodeBlock.Decorations)
    public PartStyle? Highlight, Outline, Squiggle, Strike, Underline, Line, Dots;
    // What the editor marks, each laid over its kind's look
    public PartStyle? FindMatch, CurrentFindMatch;        // Highlight, Outline
    public PartStyle? ReadOccurrence, WriteOccurrence;    // Highlight
    public PartStyle? BracketMatch;                       // Outline
    public PartStyle? SnippetStop;                        // Highlight
    public PartStyle? Preview;                            // Line: the range the go-to field reads
    public PartStyle? DefinitionLink;                     // Underline
    public PartStyle? Composition;                        // Underline: what an input method is composing
    public PartStyle? Error, Warning, Information;        // Squiggle
    public PartStyle? Hint;                               // Dots
}
public sealed record CodeGutterMarks
{
    public PartStyle? Rest;                               // the dot: its size, its corners
    public PartStyle? Breakpoint, BreakpointDisabled, Error, Warning, Added, Modified, Removed, Current;
}
```

- A mark is a box over a range, so its look is a part's: `Background` for a wash, `Border` and corners for an
  outline, `Foreground` for a wave's, a strike's, an underline's and the dots' ink. A wave's height and period and
  the dots' drawing stay the component's: they are how a problem is drawn, and no author read states them.
- `CodeDecoration.Color` stays: a colour an app names for one range wins over the kind's look.
- `CodeHoverCard.SeverityColor` goes: a problem's mark, its gutter dot and the mark on its note read one member.
- The names are VS Code's meanings (`findMatch`, `wordHighlight`, `wordHighlightStrong`, `bracketMatch`,
  `rangeHighlight`, `snippetTabstop`), said in this vocabulary's words.

### D4. A diff

```csharp
public sealed record CodeDiffTheme
{
    public PartStyle? Divider { get; init; }      // between the two sides: its width and fill
    public PartStyle? Title { get; init; }
    public PartStyle? AddedCount { get; init; }
    public PartStyle? RemovedCount { get; init; }
    public IconButtonTheme? Step { get; init; }   // the two buttons that step through the changes
    public ButtonTheme? Toggle { get; init; }     // side by side, or inline
    public Space? ToolbarGap { get; init; }
    public Space? Gap { get; init; }              // between the toolbar and the code
}
```

The rows are `CodeTheme.Added`, `.Removed` and `.Filler`, which a bare `CodeBlock` handed diff rows reads too.
`Default` states today's: `Added.Line` on `Colors(Success).Subtle`, `Added.Word` on `Colors(Success).Base` at 0.2
under `TextPrimary`, the same for `Removed` in the destructive variant, `Filler.Line` on `Border` at 0.35. The
arithmetic that chose 0.2 (4.85 to 1 or more in every bundled theme, #2435) is `DesignTokenTests`' to hold against
`Default`, where the constant's summary holds it today. `CodeDiff.WordAlpha` goes.

`Added.LineNumber` and `Removed.LineNumber` state nothing in `Default`: today the number's cell is not washed. A
theme that follows Primer states them (`additionNum`, `deletionNum`).

### D5. The views are records of the code slot, and their fields and buttons take those families' slots

```csharp
public sealed record CodeListTheme                 // the completion list, and the go-to list under its field
{
    public PartStyle? Container { get; init; }
    public CodeOptionParts? Rest { get; init; }
    public CodeOptionParts? Highlighted { get; init; }   // laid over the entry the keys stand on
    public PartStyle? PageMark { get; init; }      // where the page stands in the list
    public PartStyle? Documentation { get; init; } // the selected entry's, with the rule that parts it
    public PartStyle? Heading { get; init; }       // a group's heading, and what an empty list says
    public InputTheme? Field { get; init; }        // the go-to field's `style:`
    public float? MaxWidth { get; init; }          // 560 for the go-to list
    public PresenceLook? Enter { get; init; }      // #2575's
    public PresenceLook? Exit { get; init; }
}
public sealed record CodeOptionParts { PartStyle? Row, Kind, Label, Match, Detail; }
public sealed record CodeNoteTheme                 // the hover card, the signature card and a problem's note
{
    public PartStyle? Container { get; init; }
    public PartStyle? Code { get; init; }          // a signature, in the code face
    public PartStyle? Prose { get; init; }
    public PartStyle? Muted { get; init; }         // a counter, a problem's origin
    public PartStyle? Emphasis { get; init; }      // the parameter being typed
    public PartStyle? Rule { get; init; }
    public Space? Gap { get; init; }
    public PresenceLook? Enter { get; init; }
    public PresenceLook? Exit { get; init; }
}
public sealed record CodeFindTheme
{
    public PartStyle? Container { get; init; }
    public InputTheme? Field { get; init; }        // the two fields' `style:`
    public IconButtonTheme? Action { get; init; }  // previous, next, close, and the three choices
    public ButtonTheme? Replace { get; init; }
    public PartStyle? Count { get; init; }
    public PartStyle? Error { get; init; }
    public Space? Gap { get; init; }
    public float? FieldWidth { get; init; }        // 168
}
public sealed record CodeRenameTheme { InputTheme? Field; float? Width; }
```

- **Parts of their own, not the menu's, the card's or the popover's slot.** Three reasons, each from the code or a
  page read. A completion list's rows are the code's own lines ("the editor's line height in its code face, so a
  list over the code reads as part of it", `CodeCompletionView.cs`), so a menu's row height and type are wrong for
  it. The surface places the list and the cards by arithmetic over the code's grid, so their padding and border are
  numbers the code slot must hand the same builder. And VS Code states `editorSuggestWidget`, `editorHoverWidget`
  and `editorWidget` as groups of their own. It is #2573's answer for a picker's options ("a panel that read two
  slots would have two orders"): a language whose two are alike states the same values twice, which is data.
- **A field is a field.** The find bar's two entries, the go-to field and the rename field are `TextInput`s, so
  they are drawn by `InputTheme`, and each view lays its `Field` over the theme's as their `style:`. So with the
  buttons: `IconButtonTheme` and `ButtonTheme`, which carry kinds and sizes already. The views state a field's
  WIDTH, which is theirs.
- **`Highlighted`** is the word #2573 and #2575 chose for the entry the keys stand on, while the code keeps the
  keyboard. A hovered entry is `Rest.Row.Hover`.
- **`Match`** is the ink of the letters the typed word matched, VS Code's `highlightForeground`, with
  `Highlighted.Match` its `focusHighlightForeground`.
- **`Kind`** is the letter's cell. Its ink per kind stays the palette's (`theme.Code(InkOf(kind))`): a method's
  letter wears a function's colour, which is the reading the palette exists for.
- **A view's size is one arithmetic.** `WidthOf`, `HeightOf`, `LabelInset` and `CodeNoteBuilder`'s chrome take the
  resolved container and row, where they add constants today. Counts stay the component's: twelve rows a page, ten
  in the go-to list, 24 to 60 columns, four lines of documentation, eight lines of a note.

### D6. The rendered document: every element a part, and a run's look one value

```csharp
public sealed record MarkdownTheme
{
    public PartStyle? Heading1, Heading2, Heading3, Heading4;   // type, ink, and the room above (Padding)
    public PartStyle? Paragraph { get; init; }
    public RunStyle? Strong, Emphasis, InlineCode, Link;        // a run inside a paragraph
    public PartStyle? Quote { get; init; }        // its inset, the rule on its start side, its ink
    public PartStyle? ListMarker { get; init; }
    public PartStyle? Table, TableHeader, TableHeaderCell, TableCell;
    public DividerTheme? TableRule { get; init; } // the rules between a table's rows (#813's)
    public DividerTheme? Rule { get; init; }      // a thematic break
    public CodeTheme? Code { get; init; }         // laid over the theme's for a fence
    public DiagramTheme? Diagram { get; init; }   // laid over the theme's for a diagram's fence (#2577)
    public bool? CodeLineNumbers { get; init; }   // unchanged
    public bool? CodeInverse { get; init; }       // unchanged
    public Space? BlockGap, ListGap, MarkerGap, ListIndent;
    public static MarkdownTheme Default { get; }
}
public sealed record RunStyle                      // what a run of a text is drawn with, over the text around it
{
    public ThemeColor? Foreground { get; init; }
    public FontWeight? Weight { get; init; }
    public bool? Italic { get; init; }
    public bool? Mono { get; init; }
    public float? Scale { get; init; }            // of the size of the text around it
    public float? MaxSize { get; init; }
    // with R29:
    public TextDecoration? Decoration { get; init; }
    public ThemeColor? Background { get; init; }
    public float? BackgroundRadius { get; init; }
    public EdgeInsets? Inset { get; init; }
    public static RunStyle? Merge(RunStyle? under, RunStyle? over);
}
```

- **Where each thing the component writes goes.**

| Written in `Markdown.cs` today | Its place |
|---|---|
| a heading's role (`Heading1` to `Heading4`), `HeadingColor`, `HeadingSpace`, `SubheadingSpace` | `HeadingN.Role` or `.Type`, `.Foreground`, `.Padding` (the top side) |
| the prose role and `BodyColor` | `Paragraph` |
| `FontWeight.Bold` for a strong run, written in the component | `Strong.Weight` |
| a slanted run | `Emphasis.Italic`, which `Default` states true |
| inline code: `InlineCodeMaxSize`, `InlineCodeColor`, `Mono`, a tracking of zero | `InlineCode.MaxSize`, `.Foreground`, `.Mono`; the tracking stays zero with the code face |
| a link: no colour at all | `Link.Foreground`, which `Default` states as `ColorRole.LinkColor` |
| `QuoteIndent`, `QuotePaddingY`, `QuoteRuleWidth`, `QuoteRuleColor` | `Quote.Padding` and `Quote.Border` (its start side) |
| `MarkerColor`, and a marker in the prose role | `ListMarker` |
| `TableRadius`, `TableBorderWidth`, `TableBorderColor` | `Table` |
| `TableHeaderFill`; `TableHeaderPaddingY` and `TableCellPaddingX` | `TableHeader.Background`; `TableHeaderCell.Padding` |
| `TableCellPaddingX`, `TableCellPaddingY` | `TableCell.Padding` |
| `new Divider()` between a table's rows and for a rule, drawn by the list's slot | `TableRule`, `Rule`, each handed as that divider's `style:` |
| `new CodeBlock(…)` and `new Mermaid(…)` under the theme's slots alone | `Code` and `Diagram`, each handed as `style:` |

- **A run's look is `RunStyle`, not a `PartStyle`**, because a run is no box: it has no border, no elevation, no
  size and no states the realizers draw, and a member that moves nothing is what the census refuses.
  `RunStyle.ApplyTo` writes a `TextRun`'s own members.
- **A link is drawn in the theme's link colour**, on both targets, where it is the browser's blue on one and the
  paragraph's ink on the other. It is the one look this design changes under `PhotonTheme`, and it is a defect
  closed: the goldens of a document with a link move once, with the reason beside them.
- **A table's header cell has its own type**, where it is the prose's today; `Default` states none, and a theme
  that follows its author states one (Primer sets a header cell in semibold; not read in `primer/css`, whose table
  file was not fetched).
- The 29 loose members go. `Markdown(source, style:)` keeps its type.

### D7. A run states the line under it and the fill behind it (R29)

Every author read draws inline code on a fill with an inset and a corner, and a link in prose with a line under
it. `TextRun` has a colour, a face, a weight, a slant and a size. So:

```csharp
public enum TextDecoration : byte { None = 0, Underline = 1, LineThrough = 2 }
public readonly record struct TypeStyle(…, TextDecoration Decoration = TextDecoration.None);   // as TextCase joins it (#813, L1)
public sealed record ContentStyle { public TextDecoration? Decoration { get; init; } }          // laid over a role, and PartStyle mirrors it
public sealed record TextRun(…)
{
    public TextDecoration? Decoration { get; init; }
    public ColorToken? Background { get; init; }
    public float BackgroundRadius { get; init; }
    public EdgeInsets Inset { get; init; }       // start and end take room along the line; top and bottom are painted and take none
}
```

| | The web | Photon | Email |
|---|---|---|---|
| a line under or through | `text-decoration-line`, in the text's ink | a line at the face's own underline or strike position and thickness, per fragment | `text-decoration` inline |
| a fill behind a run | the run's `background-color`, `border-radius` and `padding` | a rounded rectangle per fragment behind the glyphs; the start and end insets are advances the line layout adds at the run's two ends | the same three properties inline |

- **A run that wraps is one box cut where the line breaks**: the corner and the inset are at the run's two ends, as
  CSS's default (`box-decoration-break: slice`) is and as `primer/css` leaves it. The other value, `clone`, "is not
  Baseline because it does not work in some of the most widely-used browsers" (MDN), so it is not what the web is
  asked for.
- Photon already knows each run's rectangles on each line (`RichTextRuns.LinksOf`, which gives a linked run its
  press regions). What is new there is the inset along the line, which is layout.
- **Held by** #2527's suite for `TypeStyle.Decoration` (a member no realizer draws fails), a cross-pin of a run's
  rectangles on both targets, wrapped and not, and a golden of Primer's inline code beside its numbers.
- It is a paint primitive, proposed under #2451 as #813's L1 was. It only adds, so the document's slice (M1) does
  not wait for it: `RunStyle`'s last four members arrive with it.

### D8. Right to left, long content, the first paint, what is heard

| Question | Answer |
|---|---|
| Right to left | unchanged: code reads left to right in every language and each surface says so (`Directionality(LeftToRight)`, #1568, #1569); a document's blocks follow the page, a quote's rule is on its start side, a list's indent on its start side |
| Content too long | a line of code scrolls sideways, never wraps; a caption is one line; a completion entry is cut by counting columns, the detail first; a note wraps to eight lines; a document's paragraph wraps |
| A long file | a block builds the rows in view, and resolves its slot once per build, never per row |
| An empty state | an empty document is an empty column; an empty go-to list says so in `Heading`'s look |
| The server's first paint | every look is data lowered to classes, so a block and a document are whole in the first paint; a mark of no width is not drawn there, as today (the server has no face to measure with) |
| What a screen reader hears, and the keys | unchanged: the surface is a multiline text box, the options are a list the entry names, a note is described text, a heading keeps its level, a fold's chevron says whether its lines show. No role, name or key moves |

### D9. What each language states

**`PhotonTheme`** answers `CodeTheme.Default` and `MarkdownTheme.Default`: what the components draw today, in roles,
so no pin of the variant matrix and no golden moves but a document's link (D6).

**`MaterialTheme`** states neither: Material 3 specifies no code surface and no rendered document, so each is
`Default`'s anatomy in Material's roles and type scale, said beside it, as its file upload is (#2573).

**A language that states one** fills the slot from its own files in #2454: Primer's from `codeMirror`, `diffBlob`
and `primer/css`'s markdown (the first that needs `Added.LineNumber`, `Folded.Line.Hover`, an inline code's fill and
a quote in the muted ink), Carbon's snippet from `_code-snippet.scss`.

Not stated, because not read: `primer/css`'s `headings.scss`, `lists.scss`, `tables.scss` and its link rule; Carbon's
`code-01` values; what VS Code's default themes give each colour; any HIG page.

### D10. Where this meets spacing as a theme token (#2448)

#2448 lists eleven of `MarkdownTheme`'s members to retype. Whichever lands second writes these:

| A spacing: `Space?` once #2448 is on `main` | A size: `float?` either way |
|---|---|
| `CodeTheme.CornerGap`; `CodeDiffTheme.ToolbarGap`, `.Gap`; `CodeNoteTheme.Gap`; `CodeFindTheme.Gap` | `CodeListTheme.MaxWidth`; `CodeFindTheme.FieldWidth`; `CodeRenameTheme.Width` |
| `MarkdownTheme.BlockGap`, `.ListGap`, `.MarkerGap`, `.ListIndent` | `RunStyle.Scale`, `.MaxSize`, `.BackgroundRadius` |
| every `PartStyle.Padding`: the container's inset, the gutter's, a row's, a heading's room above, a quote's, a cell's | every `PartStyle.Width` and `.Height`: a gutter marker's dot, a page mark, a divider between two sides, a row's height |
| `RunStyle.Inset` and `TextRun.Inset`, an `EdgeInsets` | |

Each `Default` states a spacing as the step the component writes today, never its number. Seven of #2448's eleven
members of `MarkdownTheme` leave its list, folded into a part's `Padding` (`HeadingSpace`, `SubheadingSpace`,
`QuoteIndent`, `QuotePaddingY`, `TableCellPaddingX`, `TableCellPaddingY`, `TableHeaderPaddingY`). Three of today's
defaults are off the 4dp grid and keep their literal (`BlockGap` 14, `MarkerGap` 10, a heading's 10 and 6).

**The code's grid adds spacings to sizes, and resolves them first**, as #2448 requires ("two spacings do not add: a
sum is resolved first"): `MetricsFor` turns the container's padding into dp before `WidthFor`, the gutter's width,
the editor's grid and a view's width add it to columns of text.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| The slot and its sets | a part look becomes a `BoxStyle`; the slot crosses in the theme's JSON as the others do (`ThemeBridge.SlotJson`), with a hand-written mirror in `theme-slots.ts` | read directly | a `CodeBlock` and a `Markdown` are drawn; an email has no editor and no state | `ThemeSlotsTests` (every member crosses, `Merge` lays every member); the census: the family's file holds only `kept:`, and draws what "The census" below lists; a source test per component |
| The caret | `CodeSurface.CaretColor`, as today | the same | none | the census reads `CodeSurface.CaretColor`, which `Caret` moves |
| The inverse slab | #1383's `color-scheme` on the slab's box | the mode of the slab's emit state | the dark leg inline | #1383's cross-pin, at Standard and More, extended to a mark and a gutter marker |
| The grid | one resolution in `MetricsFor` | the same numbers | none | a caret's rectangle and a band's on both targets under a slot whose container states another inset: they move by it, together |
| A run's line and fill (R29) | D7 | D7 | D7 | D7 |

**The census.** It builds a `Markdown` and a `Mermaid` from one plausible string today, so it draws a paragraph and a
block of code. Each gets an override in `ComponentCatalog.Overrides`, as a calendar and a tree have: a document with
every element (four headings, a paragraph with a strong, a slanted, a code and a linked run, a quote, a nested list,
a table, a rule, a fence); a block with a caption, a copy button, a marker of each gutter kind, a decoration of each
kind, an active line, a selection, a folded region and each kind of row; an editor with its completion list open on
a documented entry, a note of each kind, the go-to list, the find bar with a count and an error, and the rename
field; a diff side by side and inline. `ControlForm` opens the find bar today; the other views open through the
controller the same way.

**What a target itself cannot do.** Nothing new. An email draws a block and a document and no editor, which it has
never drawn.

## The slices

The plan gave the family 8 points. It is 29, in five slices that each hold something a person can use.

| # | What holds | Type | Points | Breaks or adds | Issue | Depends on |
|---|---|---|---|---|---|---|
| E1 | A code block's frame, gutter, rows and marks take their look from the theme | User Story | 8 | breaks | new, under #2576 | #1383 (the subtree's mode) |
| E2 | A diff's rows, divider and toolbar take their look from the theme | User Story | 3 | breaks | new, under #2576 | E1 |
| E3 | The views over the code take their look from the theme | User Story | 5 | adds | new, under #2576 | E1; #815 (a field's slot); #2575's O1 for `Enter` and `Exit` |
| M1 | A rendered document's every element takes its look from the theme | User Story | 5 | breaks | new, under #2576 | E1 (`Code`); #813's L3 (`DividerTheme`); #2577's G1 (`Diagram`) |
| T1 | A run of text states the line under it and the fill behind it | User Story | 8 | adds | new, under #2451 | none |

**Breaks, so before the tag: 16** (E1: three statics of `CodeBlock`, `FillerColor` and two members of `CodeMetrics`
go, and `With` gains a parameter; E2: `CodeDiff.WordAlpha`; M1: the 29 members of `MarkdownTheme`).
**Adds: 13** (E3 changes internals alone; T1 adds members). Both can follow the tag with nothing broken; the census
keeps the views' lines until E3 lands, and `RunStyle` gains its last four members with T1.

#2576 stays as the parent and closes with the last of E1, E2, E3 and M1.

## The surface that moves

Arrive: `CodeTheme`, `CodeRowParts`, `CodeMarks`, `CodeGutterMarks`, `CodeDiffTheme`, `CodeListTheme`,
`CodeOptionParts`, `CodeNoteTheme`, `CodeFindTheme`, `CodeRenameTheme`; `IAppTheme.CodeSurfaces`;
`With(codeSurfaces:)`; `style:` on `CodeBlock`, `CodeEditor` and `CodeDiff`; `CodeMetrics.Inset`; `RunStyle`;
`MarkdownTheme`'s members of D6 and its `Default`; with T1, `TextDecoration` and the members of D7.

Go: `CodeBlock.InkFor`, `.SelectionFor`, `.SurfaceFor`, `.FillerColor`; `CodeMetrics.ContentLeft`, `.ContentTop`;
`CodeDiff.WordAlpha`; the 29 members of `MarkdownTheme`. The lines an app meets:

- `new MarkdownTheme { Heading1 = TypeRole.Display }` is `new MarkdownTheme { Heading1 = new() { Role =
  TypeRole.Display } }`.
- `QuoteRuleColor = c, QuoteRuleWidth = 4` is `Quote = new() { Border = Border.Only(BorderSides.Start, 4, c) }`
  (a `Border` converts to the part's `ThemeBorder`).
- `TableHeaderFill = c` is `TableHeader = new() { Background = c }`.
- `BodyColor = c` is `Paragraph = new() { Foreground = c }`.
- An editor of the app's own that asked `CodeBlock.InkFor(inverse, theme)` reads
  `CodeTheme.Merge(CodeTheme.Default, theme.CodeSurfaces)`.
- A call of `theme.With(…)` that names its arguments, as every example does, writes nothing.

Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`, the bridge's pinned JSON,
`docs/design/tokens.json`, the served runtime's delta (the slot's mirror is in the core, as every slot's is), the
wiki's Code Editor, Components and Fields and Styles pages in five languages under each release's mark, and the
Upgrading entry for the lines above. The company site states none of these members; its `/code-samples` text is
searched in each slice.

## Open, the owner's

Each recommendation first.

1. **The split and its 29 points**, T1 under #2451. Recommended: as tabled; E3 and T1 after the tag if the tag is
   near.
2. **The slot's name.** Recommended: `CodeSurfaces`, the palette untouched. The other way is to rename the palette
   `Syntax(CodeTokenKind)`, which is what it is (Primer's `prettylights.syntax`), and give the slot `Code` as the
   issue writes it: it breaks every theme that overrides the palette, and none of the five apps does.
3. **A caret's shape.** Its colour is the slot's. Its width (2) and blink (500 ms) are constants of the engine and
   the node, and no author read states them in a theme. Recommended: leave them, and add `CaretWidth` and a blink
   with the first language whose reference caret differs, in #2454, measured there.
4. **A link's hover.** A linked run has no state a theme states: a run is no control, so `RunStyle` has no hover.
   Recommended: not now; with the language that needs it, as a diff on the run that the realizers draw, under
   #2451.
5. **A document's fifth and sixth heading, a struck run, an image and a task list.** The parser reads none
   (`MarkdownBlocks.cs`), so no look is stated for them. Each adds. Recommended: stories of their own, after the
   tag.
6. **The palette in the inverse slab.** The dark leg of `Code(kind)` is drawn on `#101418` and not on the theme's
   dark surface. Whether each kind reads at 4.5 to 1 there is `DesignTokenTests`' to hold once the slab is a
   subtree in the dark mode. Recommended: hold it in E1, and correct `Default.Inverse` where a kind fails.
7. **The names**: `CodeTheme`, `CodeSurfaces`, `CodeRowParts`, `Line`, `Word`, `Filler`, `Folded`, `SnippetStop`,
   `Preview`, `PageMark`, `RunStyle`, `Scale`, `TextDecoration`, `LineThrough`, `Inset`.

## Sources, each read on 2026-12-27

- VS Code, the theme colour reference, in two reads (to 100,000 characters, and from there):
  <https://code.visualstudio.com/api/references/theme-color>
- Primer's tokens at `main`, under <https://raw.githubusercontent.com/primer/primitives/main/src/tokens/>:
  `component/codeMirror.json5`, `component/diffBlob.json5`, `functional/color/syntax.json5`,
  `functional/color/bgColor.json5`; the two folders' listings through GitHub's API
- Primer's CSS at `main`: <https://raw.githubusercontent.com/primer/css/main/src/markdown/code.scss>,
  <https://raw.githubusercontent.com/primer/css/main/src/markdown/markdown-body.scss>
- Carbon at `main`:
  <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/code-snippet/_code-snippet.scss>
- Flutter: <https://api.flutter.dev/flutter/material/TextSelectionThemeData-class.html>,
  <https://api.flutter.dev/flutter/material/TextField/cursorWidth.html>,
  <https://api.flutter.dev/flutter/painting/TextStyle-class.html>,
  <https://pub.dev/documentation/flutter_markdown/latest/flutter_markdown/MarkdownStyleSheet-class.html>
- Compose Material 3's token folder at `androidx-main`, through GitHub's API (read to `MeasurementTokens.kt`)
- .NET MAUI: <https://raw.githubusercontent.com/dotnet/docs-maui/main/docs/user-interface/controls/editor.md>
- MDN, `box-decoration-break`: <https://developer.mozilla.org/en-US/docs/Web/CSS/box-decoration-break>

Not reached: `flutter_markdown`'s `style_sheet.dart` on GitHub (404), so what `fromTheme` gives each member is not
claimed. Not read: <https://m3.material.io>; VS Code's "Text colors" and quick input sections, which the two reads
did not hold; the values VS Code's default themes give a colour; `primer/css`'s headings, lists, tables and link
rules; Carbon's type styles; SwiftUI's `TextEditor`; Fluent UI Blazor; Polaris, the Atlassian Design System,
Lightning and Ant Design for a code block; a device or a simulator. Not measured: anything, a linked run's colour
in a browser included. Group 1 of the tasks is what this rests on.
