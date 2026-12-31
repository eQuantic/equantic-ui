using System;
using System.Collections.Generic;
using System.Linq;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// CODE, read. Syntax-coloured through the theme's palette, numbered in a gutter, with the marks an
/// IDE hands in over it — diagnostics, search matches, a debugger's current line.
/// <para>
/// Every line becomes a Row of coloured Text runs, which is why it needs no engine support beyond
/// the monospaced face: the same tree draws as GPU pixels and as DOM. The editable twin
/// (<c>CodeEditor</c>) is this surface plus a caret and a keyboard — the drawing is shared, because
/// what an editor shows between keystrokes is exactly this.
/// </para>
/// </summary>
public sealed class CodeBlock : StatelessComponent
{
    public CodeBlock(string code, string? language = null)
    {
        Document = CodeDocument.FromText(code);
        Language = CodeLanguages.For(language);
    }

    /// <summary>
    /// The advanced pair — an existing document and an already-resolved language (what
    /// <c>CodeEditor</c> hands over every rebuild). A FACTORY rather than a second constructor:
    /// the transpiled twin keeps ONE constructor shape, and a C# overload picked at compile time
    /// has no runtime discriminator on the other side — the string body ran against a document
    /// and died in the first browser that mounted an editor.
    /// </summary>
    public static CodeBlock Of(CodeDocument document, ICodeLanguage language) =>
        new("") { Document = document, Language = language };

    public CodeDocument Document { get; init; }
    public ICodeLanguage Language { get; init; }

    /// <summary>The numbers down the left. Off for a snippet in a paragraph, on for a file.</summary>
    public bool ShowLineNumbers { get; init; } = true;

    /// <summary>The number the first line carries — a fragment quoted from line 120 says 120.</summary>
    public int FirstLineNumber { get; init; } = 1;

    /// <summary>Caps the height and scrolls past it; 0 = as tall as the code.</summary>
    public float MaxHeight { get; init; }

    /// <summary>How many cells apart the tab stops are: the language's indent width, the number the
    /// editor's engine places its carets by (<c>CodeEditorController.CellsOf</c>).</summary>
    private int TabSize => Language.Rules.IndentWidth;

    /// <summary>
    /// Whether the block is the WHOLE widget — its own slab, its own viewport — or bare content
    /// that something outside frames and scrolls.
    /// <para>
    /// True for a snippet. False when an editor wraps it, and the reason is the caret: the marks
    /// are drawn against the surface that holds them, so a block scrolling INSIDE that surface puts
    /// the code in one coordinate space and the marks in another. Scroll a long line sideways and
    /// the text moves while the caret stays behind, and a click is read at the column it would have
    /// hit had nothing scrolled. Scrolling the surface instead keeps the marks, the code and the
    /// pointer in one space by construction — no compensation to keep in sync anywhere.
    /// </para>
    /// </summary>
    public bool Standalone { get; init; } = true;

    /// <summary>The size of the code itself; the gutter follows it.</summary>
    public SizeVariant Size { get; init; } = SizeVariant.Small;

    /// <summary>A dark slab in BOTH modes (a code sample in documentation), instead of the
    /// theme's surface. What the design system does when code is a figure, not a control.</summary>
    public bool Inverse { get; init; }

    /// <summary>Lines to point at — an error's line, a diff hunk, the statement being debugged.</summary>
    public IReadOnlyList<CodeGutterMarker> GutterMarkers { get; init; } = [];

    /// <summary>Ranges to mark: search matches, the symbol under the caret, a squiggle.</summary>
    public IReadOnlyList<CodeDecoration> Decorations { get; init; } = [];

    /// <summary>The lines to wash — every caret's line in an editor (#1012), a debugger's stop.</summary>
    public IReadOnlyList<int> ActiveLines { get; init; } = [];

    /// <summary>
    /// The selection, as the engine measured it: one band per line, in the surface's own coordinates
    /// (<c>CodeEditorController.SelectionBands</c>). Drawn HERE, in the block's own mark layer —
    /// under the text and over the active line — rather than by a realizer on top of everything:
    /// painted from outside, a band sat under whatever layer the block raised (a decoration's) and
    /// vanished the moment the caret touched a bracket.
    /// </summary>
    public IReadOnlyList<Rect> SelectionBands { get; init; } = [];

    /// <summary>
    /// The text every selection covers, by position, in document order (#1012): their bands are
    /// <see cref="SelectionBands"/>, and their glyphs take the theme's <see cref="IAppTheme.OnSelection"/>
    /// when the theme names one, so a selection a theme draws opaque stays readable over its band. None,
    /// the default, recolours nothing.
    /// </summary>
    public IReadOnlyList<CodeRange> Selections { get; init; } = [];

    /// <summary>
    /// How many cells the widest line takes, when whoever composes the block keeps it across builds
    /// (an editor does: <c>CodeEditorController.WidestLine</c>, kept beside the document). Null, the
    /// default, has the block measure every line of the document, which a snippet can afford and a
    /// long file scrolled a step at a time cannot. 0 is a width like any other: a file of empty lines.
    /// </summary>
    public int? WidestLine { get; init; }

    /// <summary>
    /// Where a line of the document lands on the grid, when whoever composes the block keeps it (an editor does:
    /// <c>CodeEditorController.CellsOf</c>, with what a language service says inside the line, #1124). Null, the default,
    /// has the block map each line it draws.
    /// </summary>
    public Func<int, CodeLineCells>? LineCells { get; init; }

    /// <summary>Draws a thin guide at every step of the indentation (#1125), under the code. Off by default, for a
    /// sample a few lines long. An editor draws them.</summary>
    public bool ShowIndentGuides { get; init; }

    /// <summary>The line whose block has its guide drawn stronger, the caret's in an editor. Null, the default, has
    /// none.</summary>
    public int? ActiveGuideLine { get; init; }

    /// <summary>
    /// The guides of the document, when whoever composes the block keeps them across builds (an editor does:
    /// <c>CodeEditorController.IndentGuides</c>). Null, the default, has the block read the lines it draws, and the ones
    /// between them and <see cref="ActiveGuideLine"/>, at every build.
    /// </summary>
    public CodeIndentGuides? IndentGuides { get; init; }

    /// <summary>Colours each pair of brackets by how deep it is, and one that closes nothing as a mistake (#1125). Off by
    /// default, and an editor does it.</summary>
    public bool ColorBrackets { get; init; }

    /// <summary>
    /// The rows the lines are drawn on, when a row is not simply a line (docs/CODE-EDITOR-PLAN.md, the
    /// shape, §9): the padding that keeps two sides of a diff level, the lines a change removed drawn
    /// between the lines that replaced them, a run of unchanged lines folded into one row. Null, the
    /// default, draws a row per line. The window, its spacers, the gutter and every mark count in
    /// rows, and an editor places its caret on the same map (<c>CodeGrid.Rows</c>).
    /// </summary>
    public CodeRows? Rows { get; init; }

    /// <summary>The document a filler row shows its source line from: the original, in an inline
    /// diff, whose removed lines are drawn between the lines that replaced them.</summary>
    public CodeDocument? FillerDocument { get; init; }

    /// <summary>What colours <see cref="FillerDocument"/>, kept across builds like
    /// <see cref="Highlighter"/>. Null has the block make its own.</summary>
    public CodeHighlighter? FillerHighlighter { get; init; }

    /// <summary>Ranges of <see cref="FillerDocument"/> to mark where its lines are drawn: a removed
    /// line's wash, and the words it lost.</summary>
    public IReadOnlyList<CodeDecoration> FillerDecorations { get; init; } = [];

    /// <summary>The wash of a row that shows no line: a diff's padding, the gap a patch left out, a
    /// folded run. Null leaves them the slab's own.</summary>
    public ColorToken? FillerColor { get; init; }

    /// <summary>A press on a folded run's row, with the first line it hides: a diff opens it.</summary>
    public Action<int>? OnPlaceholderPressed { get; init; }

    /// <summary>
    /// The regions the code folds into (#1119): the gutter shows a chevron beside each one's header line, pointing
    /// down while it is open and right while it is folded, and a folded header shows <c>⋯</c> after its text. None,
    /// the default, draws neither, and the gutter keeps its width.
    /// </summary>
    public IReadOnlyList<CodeFold> Folds { get; init; } = [];

    /// <summary>The header lines of the folded regions among <see cref="Folds"/>.</summary>
    public IReadOnlyList<int> FoldedLines { get; init; } = [];

    /// <summary>A press on a region's chevron or on a folded header's <c>⋯</c>, with the region's header line.</summary>
    public Action<int>? OnFoldPressed { get; init; }

    /// <summary>How wide a marker is, and the room it takes in the gutter, left of the widest line number, which a marker in
    /// less of it cut to an ellipsis (#3160).</summary>
    private const float MarkerSize = 7;
    private const float MarkerSlot = MarkerSize + Space.S1;

    /// <summary>The room a chevron takes in the gutter, right of the line numbers.</summary>
    internal const float FoldSlot = IconSize.Sm + Space.S1;

    /// <summary>Shown top-right, over the code — a file name, a language label.</summary>
    public string? Caption { get; init; }

    /// <summary>Puts a Copy button in the corner when the app can reach a clipboard.</summary>
    public Action? OnCopy { get; init; }

    /// <summary>A press on a gutter row — where an IDE toggles a breakpoint.</summary>
    public Action<int>? OnGutterPressed { get; init; }

    /// <summary>
    /// The grid to draw on, when a caller has already measured it. An editor places its caret at
    /// <c>contentTop + line × lineHeight</c>; if this block measures a different line height —
    /// which it will the moment the two are built with contexts of different density — the caret
    /// sits between lines and drifts further with every line down the file.
    /// </summary>
    public CodeMetrics? Metrics { get; init; }

    /// <summary>Reused across frames by an editor, so colouring stays incremental. Null = the
    /// block makes its own, which is right for a snippet that never changes.</summary>
    public CodeHighlighter? Highlighter { get; init; }

    /// <summary>
    /// Where the viewport currently sits, and how tall it is. Given both, only the lines you can SEE
    /// are built, and the rest of the document's height is a spacer — which is the difference between
    /// a file that opens and a file that hangs the frame. Zero height = build everything, which is
    /// right for a snippet, all of it on screen.
    /// </summary>
    public float ViewportOffset { get; init; }
    public float ViewportHeight { get; init; }

    /// <summary>
    /// How wide the viewport turned out to be. The content is never NARROWER than this, so a click
    /// in the empty space to the right of a short line still lands on that line — and never wider
    /// than it needs to be, so a long line scrolls instead of stretching the pane it sits in.
    /// Zero = as wide as the code, which is right for the first frame and for a snippet.
    /// </summary>
    public float ViewportWidth { get; init; }

    /// <summary>
    /// How far across the view stands over the code. Of a line longer than <see cref="LongLine"/> the block then builds the
    /// columns a view <see cref="ViewportWidth"/> wide shows from there, as it builds the rows. Null, which a block an app
    /// draws by itself says, draws every line whole: the browser's own selection and its find read the page there.
    /// </summary>
    public float? ViewportLeft { get; init; }

    /// <summary>Reported when the viewport moves or resizes — an editor feeds these back in. The viewport's is the code's
    /// visible HEIGHT, the one extent of the scroll view's reported size that a window of lines is measured in.</summary>
    public Action<float>? OnScrolled { get; init; }
    public Action<float>? OnViewportChanged { get; init; }

    /// <summary>
    /// Where the code SITS, in dp. The editable twin needs exactly these numbers to place a caret,
    /// and two independent calculations of them would drift by a pixel and then by a character —
    /// so there is one, and both surfaces read it.
    /// </summary>
    public readonly record struct CodeMetrics(
        TypeStyle Style, float LineHeight, float ColumnWidth, float GutterWidth)
    {
        /// <summary>
        /// Where column 0 begins, measured from the CODE's own box — the code's left padding, and
        /// nothing else.
        /// <para>
        /// It used to include the gutter, because the gutter used to sit inside the thing that
        /// scrolls. That is what made a pinned gutter impossible: scrolling sideways slid real code
        /// under the numbers, and an opaque column hid it. The gutter is a sibling of the code now,
        /// outside the scroll, so every column sum starts where the code starts — the caret, the
        /// selection and every decoration at once, which is why this is one property and not three.
        /// </para>
        /// </summary>
        public float ContentLeft => Space.S3;

        /// <summary>Where line 0 begins: the slab's vertical padding.</summary>
        public float ContentTop => Space.S3;

        /// <summary>A digit for each of the gutter's longest number, which gives it their width where no text is measured.
        /// Zeros, which are as wide as any digit here, so a line more changes them only where it changes the width: a row is
        /// built again when its metrics say something else.</summary>
        public string GutterText { get; init; } = "";

        /// <summary>Whether a text service measured the grid. A server has none, and there every width counted from a column
        /// is 0: what stands on a column has no place yet, and what is as wide as the code takes the room it is given.</summary>
        internal bool Measured => ColumnWidth > 0;

        /// <summary>What a heading and strong text are drawn in: the code's style, bold where the bold face is as wide, and the
        /// code's own where it is not, since the caret stands on columns of one width.</summary>
        public TypeStyle Strong { get; init; } = Style;

        /// <summary>What emphasised text is drawn in: the code's style, slanted where the slanted face is as wide, and the code's
        /// own where it is not.</summary>
        public TypeStyle Slanted { get; init; } = Style;

        /// <summary>The style a token of <paramref name="kind"/> is drawn in.</summary>
        internal TypeStyle StyleOf(CodeTokenKind kind) => kind switch
        {
            CodeTokenKind.Heading or CodeTokenKind.Strong => Strong,
            CodeTokenKind.Emphasis => Slanted,
            _ => Style,
        };
    }

    /// <summary>
    /// The metrics this block draws on: the editor's when it hands them over, which hold the chevrons' column
    /// already, or its own, with the column when it can fold (#1119), so a block that folds by itself keeps its
    /// numbers whole.
    /// </summary>
    private CodeMetrics OwnMetrics(ComponentContext context)
    {
        if (Metrics is { } given) return given;
        var own = MetricsFor(context, Size, ShowLineNumbers, FirstLineNumber + Document.LineCount - 1);
        return ShowLineNumbers && (Folds.Count > 0 || OnFoldPressed is not null)
            ? own with { GutterWidth = own.GutterWidth + FoldSlot }
            : own;
    }

    /// <summary>The metrics for a block of these settings, measured through the context.</summary>
    public static CodeMetrics MetricsFor(ComponentContext context, SizeVariant size,
        bool showLineNumbers, int lastLineNumber)
    {
        // Grows with the person's text size up to 1.3, as every other control's type does. The row grows with it: the
        // gutter, the caret, the selection and the folds all read the one number, the code's own line box times 1.15, at
        // the text size the frame states, which is what the text is drawn at (on the web, the browser's own).
        // The code's size is the one the ladder's look of this size states, by its type or its role (#2570).
        var labelSize = ControlMetrics.LabelType(context, ControlMetrics.Container(context, size), size).Size;
        var style = TypeStyle.OfSize(labelSize, FontWeight.Regular, 0f, TypeScaling.Linear(1, 1.3f)) with { Mono = true };
        // The gutter is as wide as its widest number — measured, not guessed, because a file with
        // 1000 lines needs a column a file with 10 does not — and a marker beside it, whichever line it is on.
        var widest = new string('0', lastLineNumber.ToString().Length);
        var gutter = showLineNumbers
            ? MarkerSlot + MathF.Ceiling(context.MeasureText(widest, style)) + Space.S3
            : 0;
        var column = context.MonoAdvance(style);
        return new CodeMetrics(style, MathF.Round(style.ScaledLineHeight(context.TypeScale) * 1.15f), column, gutter)
        {
            GutterText = widest,
            Strong = OnColumns(context, style with { Weight = FontWeight.Bold }, style, column),
            Slanted = OnColumns(context, style with { Italic = true }, style, column),
        };
    }

    /// <summary><paramref name="style"/> when its letters are as wide as <paramref name="column"/>, and
    /// <paramref name="otherwise"/> when they are not. Two hundred of them have to end within half a column of where they
    /// should.</summary>
    private static TypeStyle OnColumns(ComponentContext context, TypeStyle style, TypeStyle otherwise, float column) =>
        MathF.Abs(context.MonoAdvance(style) - column) * 400 <= column ? style : otherwise;

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var highlighter = Highlighter ?? new CodeHighlighter(Language);
        // The EDITOR's numbers when it has them: it already measured to place a caret, and a caret
        // measured against one grid over lines drawn on another is a caret that drifts down the
        // file. One measurement, one grid, whatever the two contexts happen to say.
        var metrics = OwnMetrics(context);
        var lineHeight = metrics.LineHeight;
        _measure = context.MeasureText;
        _spacesLetters = null;

        var ink = Inverse ? CodeInk : theme.TextPrimary;
        var surface = Inverse ? CodeSlab : theme.SurfaceSubtle;

        // The WINDOW: the rows the viewport can show, plus a margin either side so a scroll of one
        // row does not have to build anything. Above and below it, one spacer each, so the content
        // is as tall as the file and the scrollbar tells the truth. A row is a line until Rows says
        // otherwise, and the lines the window holds are the ones anything is marked on.
        var (first, last) = Window(lineHeight);
        var (firstLine, lastLine) = LinesIn(first, last);

        // The viewport's width, and NEVER less than the longest line's.
        //
        // Filling alone was why the sideways scroll never scrolled: a scroll view whose content is
        // exactly its own size has nothing to move, so long lines were simply cut off, and a click
        // past the cut sent the caret somewhere the reader could not see. Sizing to the code alone
        // is the opposite mistake — a short file would end where its longest line ends, and a click
        // in the empty space to the right of it would land on nothing at all.
        //
        // Measured from the widest line in the FILE rather than the widest one on screen: the width
        // must not change as the window scrolls, or the content would breathe under the reader.
        var widest = 0;
        if (WidestLine is { } known) widest = known;
        else
        {
            for (var index = 0; index < Document.LineCount; index++)
                widest = Math.Max(widest, LineCells is { } kept ? kept(index).Width : CodeLineCells.WidthOf(Document.Line(index), TabSize));
            // The lines drawn from another document are code on these rows too.
            if (FillerDocument is { } fillers)
            {
                for (var index = 0; index < fillers.LineCount; index++)
                    widest = Math.Max(widest, CodeLineCells.WidthOf(fillers.Line(index), TabSize));
            }
        }
        var codeWidth = WidthFor(widest * metrics.ColumnWidth, metrics);
        // A folded header draws its marker past its text (#1119), so the code is as wide as that too: the widest
        // line's marker would otherwise be cut where the sideways scroll cannot reach, which Photon sizes by this.
        foreach (var header in FoldedLines)
        {
            if (header < 0 || header >= Document.LineCount || FoldAt(header) is not { } fold) continue;
            var cells = CellsOf(header).Width + CodeLineCells.WidthOf(MarkerOf(fold), TabSize);
            codeWidth = MathF.Max(codeWidth, WidthFor(cells * metrics.ColumnWidth + MarkerRoom, metrics));
        }

        // The other document's own colouring: a highlighter keeps one document's state, and sharing
        // one between two would re-colour both from the top on every build.
        var fillerHighlighter = FillerDocument is null ? null : FillerHighlighter ?? new CodeHighlighter(Language);
        // A line is as wide as its text, whatever the code was taken for: a stretched one is as wide as the code, and on a
        // server, where nothing is measured, that is no width at all and the line would be cut to its ellipsis.
        var lines = new Column(gap: 0, cross: CrossAlign.Start) { Width = SizeValue.Fill };
        if (first > 0) lines.Add(Spacer.Fixed(first * lineHeight));
        for (var row = first; row <= last; row++)
            lines.Add(RowView(row, highlighter, fillerHighlighter, metrics, ink, theme));
        if (last < RowCount - 1)
            lines.Add(Spacer.Fixed((RowCount - 1 - last) * lineHeight));

        // The slab's own padding above the first line and below the last, on the LINES rather than on
        // the block: the mark layer beside them starts at the surface's corner, so every rectangle
        // the engine answers — in the surface's own coordinates — lands where it says.
        VisualNode content = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.Symmetric(0, Space.S3),
        }, lines);

        // The room the page gives it, where no text was measured: a wash of no width is one no reader of that page sees.
        var width = metrics.Measured ? SizeValue.Fixed(MathF.Max(codeWidth, ViewportWidth)) : SizeValue.Fill;

        // The MARK LAYER, under the lines. Everything that marks the code without being it lives
        // here, in one paint order, so it is the same order on every target: the active line's wash,
        // then the matches, then the selection, then the outlines and the lines under the text. The
        // text is painted after all of it and reads over it; only the caret, which must blink, is
        // left to the realizer, which paints it on top.
        var marks = new Stack { Width = SizeValue.Fill };
        // A changed line's wash is under everything else, so the words that changed, the caret's
        // line and the selection all read over it.
        AddMarks(marks, LinePass, metrics, theme, first, last, firstLine, lastLine, width);
        foreach (var activeLine in ActiveLines)
        {
            if (activeLine < 0 || activeLine >= Document.LineCount || !Shows(activeLine)) continue;
            marks.Add(new Positioned(new Box(new BoxStyle
            {
                Width = width,
                Height = lineHeight,
                Background = Inverse ? CodeSlabActive : theme.Colors(Variant.Primary).Subtle,
            }), top: metrics.ContentTop + RowOf(activeLine) * lineHeight, start: 0));
        }
        if (ShowIndentGuides) AddGuides(marks, metrics, theme, first, last, firstLine, lastLine);
        AddMarks(marks, HighlightPass, metrics, theme, first, last, firstLine, lastLine, width);
        if (SelectionBands.Count > 0)
        {
            // …and the selection's bands, one per line, drawn for the lines in the window only: a
            // select-all over a long file was a band per line of it, each build.
            var band = SelectionFor(Inverse, theme);
            var windowTop = metrics.ContentTop + first * lineHeight;
            var windowBottom = metrics.ContentTop + (last + 1) * lineHeight;
            foreach (var rect in SelectionBands)
            {
                if (rect.Y + rect.Height <= windowTop || rect.Y >= windowBottom) continue;
                marks.Add(new Positioned(new Box(new BoxStyle
                {
                    Width = rect.Width,
                    Height = rect.Height,
                    Background = band,
                    CornerRadius = new CornerRadii(1),
                }), top: rect.Y, start: rect.X));
            }
        }
        AddMarks(marks, OutlinePass, metrics, theme, first, last, firstLine, lastLine, width);
        // The layer stands for as long as the block can be marked, and not only while a mark is in the window: taken out
        // with the last one, it gave the lines another parent, and a browser made every one of them again as the caret's
        // line left the view and as it came back (#3114).
        if (!Standalone || ShowIndentGuides || ActiveLines.Count > 0 || SelectionBands.Count > 0 || Decorations.Count > 0
            || FillerDecorations.Count > 0)
        {
            var layered = new Stack { Width = SizeValue.Fill };
            layered.Add(marks);
            layered.Add(content);
            content = layered;
        }

        // A NUMBER, not a Fill: the two targets disagree about what filling means inside a sideways
        // scroll view. A page resolves 100% against the scroller; Photon measures the content
        // unbounded on the scroll axis, which is the point of a scroll view — so a Fill there has
        // nothing to fill and collapses to the code. Taking the width the viewport REPORTED settles
        // it in one arithmetic both realizers already agree on. The page a server writes has no such number, and is a page.
        VisualNode body = new Box(new BoxStyle { Width = width }, content);

        // Bare CONTENT, exactly as wide as the code: no slab, no viewport, no corner. An editor
        // frames and scrolls this from outside, and a block that framed itself here would paint a
        // second slab inside the first and clip the lines the scroll was there to reach.
        // Code reads left to right in every language, and its marks stand where the grid measured them,
        // from the left (#1568): bare content too, which a diff lays out beside another.
        if (!Standalone) return new Directionality(TextDirection.LeftToRight, body);

        // Long lines scroll sideways rather than wrapping: a wrapped line of code has lost the one
        // thing its indentation was telling you.
        body = new ScrollView(body, ScrollAxis.Horizontal) { Width = SizeValue.Fill };

        // THE GUTTER IS A SIBLING of that scroll, never a passenger in it. Inside, the numbers slid
        // away with the code and a reader lost the number of the line they were reading; overlaid on
        // top, the code slid UNDER them and the opaque column hid it. Beside it, both stay true and
        // neither has to compensate for the other.
        if (ShowLineNumbers)
        {
            var withGutter = new Row(gap: 0) { Width = SizeValue.Fill, Cross = CrossAlign.Start };
            withGutter.Add(Gutter(context));
            withGutter.Add(new Flexible(body));
            body = withGutter;
        }
        if (MaxHeight > 0)
        {
            body = new Box(new BoxStyle { Width = SizeValue.Fill, MaxHeight = MaxHeight },
                new ScrollView(body)
                {
                    Width = SizeValue.Fill,
                    OnScrolled = OnScrolled,
                    OnViewportChanged = OnViewportChanged is { } visibleHeight
                        ? viewport => visibleHeight(viewport.Height)
                        : null,
                });
        }

        var slab = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Background = surface,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Medium)),
            Clip = true,
        }, body);

        if (Corner(Caption, OnCopy, Inverse, theme) is not { } corner)
            return new Directionality(TextDirection.LeftToRight, slab);

        var layers = new Stack { Width = SizeValue.Fill };
        layers.Add(slab);
        layers.Add(corner);
        return new Directionality(TextDirection.LeftToRight, layers);
    }

    /// <summary>
    /// The caption and the copy button, as a layer over the slab: ABOVE the code, in the TRAILING
    /// corner, over the ragged right edge of code rather than over its first line, which always has
    /// text in it. Null when there is nothing to put there. The editor draws its caption with it too.
    /// <para>
    /// The layer is as wide as what it holds. It was a row as wide as the slab with a spacer pushing
    /// the two to the end, which drew the same and lay over the whole first line: on the web a press
    /// there landed on the row, so the text under it could not be selected, and in an editor the
    /// first line could not be clicked into.
    /// </para>
    /// </summary>
    public static VisualNode? Corner(string? caption, Action? onCopy, bool inverse, IAppTheme theme)
    {
        if (caption is null && onCopy is null) return null;

        var corner = new Row(gap: Space.S2) { Cross = CrossAlign.Center };
        if (caption is { } text)
        {
            corner.Add(new Text(text, TypeRole.LabelSmall,
                inverse ? CodeInkMuted : theme.TextMuted, maxLines: 1) { Mono = true });
        }
        if (onCopy is { } copy)
        {
            corner.Add(new IconButton(new Icon(Icons.Copy), SdkStrings.CopyCode)
            {
                Size = SizeVariant.Small,
                OnPressed = copy,
            });
        }

        return new Positioned(new Box(new BoxStyle
        {
            Padding = EdgeInsets.Symmetric(Space.S3, Space.S2),
        }, corner), top: 0, end: 0);
    }

    /// <summary>
    /// The line numbers, as a column of their OWN — beside the code, outside whatever scrolls it.
    /// <para>
    /// It belongs INSIDE whatever scrolls the file down and OUTSIDE whatever scrolls it across, and
    /// that nesting is the entire feature: the numbers travel down with the code and stay put as it
    /// slides across. Two shapes were tried before this one and both were wrong in the same way —
    /// inside the sideways scroll the numbers left with the code, and overlaid on top of it the code
    /// slid UNDER them and an opaque column hid real characters.
    /// </para>
    /// <para>
    /// Built over the same window and the same spacers as the code, so the two columns stay
    /// row-for-row together however far the file is scrolled. <paramref name="numberOf"/> says what a
    /// row's number is, when it is not its line's counted from <see cref="FirstLineNumber"/>: a patch
    /// numbers its lines as the file does, and an inline diff's second column numbers the lines of
    /// the other document. Null, for a row that shows none.
    /// </para>
    /// </summary>
    public VisualNode Gutter(ComponentContext context, Func<CodeRow, string?>? numberOf = null)
    {
        var theme = context.Theme;
        var metrics = OwnMetrics(context);
        var lineHeight = metrics.LineHeight;
        var (first, last) = Window(lineHeight);

        // Where no text is measured the gutter is as wide as its widest number is laid out, which is in it for that, with no
        // height and nothing to see: the page a server writes had no numbers, and the code moved as they came (#3159).
        var column = new Column(gap: 0) { Width = metrics.Measured ? SizeValue.Fixed(metrics.GutterWidth) : SizeValue.Hug };
        if (!metrics.Measured)
        {
            column.Add(new ExcludeSemantics(new Box(new BoxStyle
            {
                Height = 0,
                Clip = true,
                Padding = new EdgeInsets(MarkerSlot, 0, Folds.Count > 0 || OnFoldPressed is not null ? Space.S3 + FoldSlot : Space.S3, 0),
            }, NumberText(metrics.GutterText, metrics, theme))));
        }
        // The code's own top padding, so line 0 starts at the same height in both columns.
        column.Add(Spacer.Fixed(Space.S3));
        if (first > 0) column.Add(Spacer.Fixed(first * lineHeight));
        for (var row = first; row <= last; row++)
            column.Add(GutterCell(row, numberOf, metrics, theme));
        if (last < RowCount - 1)
            column.Add(Spacer.Fixed((RowCount - 1 - last) * lineHeight));
        return column;
    }

    /// <summary>What stands beside <paramref name="row"/>, kept while it says the same (<see cref="Memo"/>): a key typed in
    /// one line draws that line's row and no other, whatever is in view.</summary>
    private VisualNode GutterCell(int row, Func<CodeRow, string?>? numberOf, CodeMetrics metrics, IAppTheme theme)
    {
        var shown = RowAt(row);
        var isLine = shown.Kind == CodeRowKind.Line;
        var label = numberOf is { } number ? number(shown) : isLine ? (FirstLineNumber + shown.Line).ToString() : null;
        var mark = isLine ? MarkerFor(shown.Line) : null;
        var active = isLine && ActiveLines.Contains(shown.Line);
        // The slot stands whenever the block can fold, regions or none, so the numbers never move as they come
        // and go.
        var slots = Folds.Count > 0 || OnFoldPressed is not null;
        var fold = isLine ? FoldAt(shown.Line) : null;
        var folded = fold is not null && IsFolded(shown.Line);
        return new Memo(
            (shown, label, mark, (active, slots), (fold, folded, fold is null ? null : OnFoldPressed),
                isLine ? OnGutterPressed : null, (metrics, Inverse, FirstLineNumber, FillerColor)),
            () => GutterCellAt(shown, label, mark, active, slots, fold, metrics, theme)) { Key = KeyOf(row) };
    }

    private VisualNode GutterCellAt(CodeRow shown, string? label, CodeGutterMarker? marker, bool active, bool slots,
        CodeFold? fold, CodeMetrics metrics, IAppTheme theme)
    {
        var isLine = shown.Kind == CodeRowKind.Line;
        var index = shown.Line;
        // The active line's wash crosses the gutter too: a "you are here" stripe that stops at the
        // first digit reads as a rendering fault rather than as an answer. A row that shows no line carries the wash
        // its code does, so the stripe crosses both.
        ColorToken? wash = !isLine ? FillerColor
            : active ? (Inverse ? CodeSlabActive : theme.Colors(Variant.Primary).Subtle)
            : null;
        var press = isLine ? OnGutterPressed : null;
        // With regions, the chevron stands beside the number in a slot of its own, never inside the number's own
        // press (a breakpoint's): a button in a button is no control a screen reader can name (#1119). The slot is
        // room alone in a line that starts no region.
        var beside = slots && (fold is not null || press is not null);
        var numbers = new Row(gap: Space.S1, main: MainAlign.End, cross: CrossAlign.Center,
            // The GAP between the numbers and the code belongs to the gutter, which does not move.
            // Leaving it to the code's own left padding worked only until you scrolled: that padding
            // is inside the thing that scrolls, so it slid away and the digits ended up touching the
            // first character of every line.
            padding: beside ? null : new EdgeInsets(0, 0, slots ? Space.S3 + FoldSlot : Space.S3, 0))
        {
            Width = !metrics.Measured ? SizeValue.Fill
                : SizeValue.Fixed(beside ? metrics.GutterWidth - FoldSlot - Space.S3 : metrics.GutterWidth),
            Height = SizeValue.Fixed(metrics.LineHeight),
            Background = beside ? null : wash,
        };
        AddNumber(numbers, label, marker, metrics, theme);
        VisualNode numbered = press is { } pressed
            ? new Pressable(numbers, () => pressed(index), label: SdkStrings.LineNumbered(FirstLineNumber + index))
            : numbers;
        if (!beside) return numbered;

        var cell = new Row(gap: 0, cross: CrossAlign.Center,
            padding: new EdgeInsets(0, 0, fold is null ? Space.S3 + FoldSlot : Space.S3, 0))
        {
            Width = metrics.Measured ? SizeValue.Fixed(metrics.GutterWidth) : SizeValue.Fill,
            Height = SizeValue.Fixed(metrics.LineHeight),
            Background = wash,
        };
        cell.Add(metrics.Measured ? numbered : new Flexible(numbered));
        if (fold is { } region) cell.Add(FoldChevron(region, metrics, theme));
        return cell;
    }

    /// <summary>What a row's gutter says: its number, after the mark on it.</summary>
    private void AddNumber(Row numbers, string? label, CodeGutterMarker? marker, CodeMetrics metrics, IAppTheme theme)
    {
        if (marker is { } mark)
        {
            numbers.Add(new Box(new BoxStyle
            {
                Width = MarkerSize,
                Height = MarkerSize,
                Background = GutterColor(mark.Kind, theme),
                CornerRadius = new CornerRadii(Radius.Full),
            }));
        }
        if (label is { } text) numbers.Add(NumberText(text, metrics, theme));
    }

    /// <summary>A number of the gutter, drawn.</summary>
    private Text NumberText(string number, CodeMetrics metrics, IAppTheme theme) =>
        new(number, TypeRole.LabelSmall, Inverse ? CodeInkMuted : theme.TextMuted, maxLines: 1)
        {
            Mono = true,
            Tabular = true,
            StyleOverride = metrics.Style with { Weight = FontWeight.Regular },
        };

    /// <summary>
    /// <paramref name="line"/> drawn by itself over the code (#1126), where its own row is not: its number, and its text
    /// with the code <paramref name="scrolled"/> across, on the code's surface. It has the colours of the row and what is
    /// said inside it, and none of what marks a place in it: no selection, no caret's wash, and nothing to press.
    /// </summary>
    internal VisualNode PinnedLine(ComponentContext context, int line, float scrolled)
    {
        var theme = context.Theme;
        var metrics = OwnMetrics(context);
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = metrics.LineHeight };
        if (ShowLineNumbers)
        {
            // The chevrons' slot stays, so the number stands where the ones under it do.
            var slot = Folds.Count > 0 || OnFoldPressed is not null ? FoldSlot : 0;
            var numbers = new Row(gap: Space.S1, main: MainAlign.End, cross: CrossAlign.Center,
                padding: new EdgeInsets(0, 0, slot + Space.S3, 0))
            {
                Width = SizeValue.Fixed(metrics.GutterWidth),
                Height = SizeValue.Fixed(metrics.LineHeight),
            };
            AddNumber(numbers, (FirstLineNumber + line).ToString(), MarkerFor(line), metrics, theme);
            row.Add(numbers);
        }
        var text = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fixed(metrics.LineHeight) };
        text.Add(new Positioned(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(WidthFor(CellsOf(line).Width * metrics.ColumnWidth, metrics)),
            Height = SizeValue.Fixed(metrics.LineHeight),
        }, LineRow(Document, Highlighter ?? new CodeHighlighter(Language), line, metrics, InkFor(Inverse, theme), theme,
            selectable: false, key: null)), top: 0, start: -scrolled));
        row.Add(new Flexible(new Box(new BoxStyle
        {
            Width = SizeValue.Fill, Height = SizeValue.Fixed(metrics.LineHeight), Clip = true,
        }, text)));
        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fixed(metrics.LineHeight),
            Background = SurfaceFor(Inverse, theme),
        }, row);
    }

    /// <summary>The region whose header is <paramref name="line"/>, or null. Asked for every row drawn, so the
    /// regions are looked up by their header, once per block.</summary>
    private CodeFold? FoldAt(int line)
    {
        if (_foldsByHeader is null)
        {
            _foldsByHeader = new Dictionary<int, CodeFold>();
            foreach (var fold in Folds) _foldsByHeader[fold.StartLine] = fold;
        }
        return _foldsByHeader.TryGetValue(line, out var found) ? found : null;
    }

    private Dictionary<int, CodeFold>? _foldsByHeader;

    /// <summary>Whether the region whose header is <paramref name="line"/> is folded.</summary>
    private bool IsFolded(int line)
    {
        _foldedHeaders ??= [.. FoldedLines];
        return _foldedHeaders.Contains(line);
    }

    private HashSet<int>? _foldedHeaders;

    /// <summary>
    /// The chevron of <paramref name="fold"/>, down while it is open and right while it is folded, a button named by
    /// the lines it folds and saying whether they show, a press toggling it.
    /// </summary>
    private VisualNode FoldChevron(CodeFold fold, CodeMetrics metrics, IAppTheme theme)
    {
        var slot = new Row(gap: 0)
        {
            Width = SizeValue.Fixed(FoldSlot),
            Height = SizeValue.Fill,
            Main = MainAlign.End,
            Cross = CrossAlign.Center,
        };
        var folded = IsFolded(fold.StartLine);
        var from = FirstLineNumber + fold.StartLine;
        var to = FirstLineNumber + fold.EndLine;
        slot.Add(new Icon(folded ? Icons.ChevronRight : Icons.ChevronDown, MathF.Min(IconSize.Sm, metrics.LineHeight),
            Inverse ? CodeInkMuted : theme.TextMuted));
        VisualNode box = slot;
        return OnFoldPressed is { } pressed
            ? new Pressable(box, () => pressed(fold.StartLine),
                label: folded ? SdkStrings.UnfoldLines(from, to) : SdkStrings.FoldLines(from, to),
                expanded: !folded,
                // The keyboard stays with the code, as a press on VS Code's chevrons leaves it in the editor: a
                // press that took it left ⌘K ⌘J and every other key of the editor reaching a button.
                canRequestFocus: false)
            : box;
    }

    /// <summary>
    /// What names <paramref name="row"/> among the rows drawn, in the code and in the gutter. A window that moves keeps
    /// the rows it still holds, and draws only the ones that come into it: matched by position, every row in view took
    /// the text of another at each step of a scroll (#3114).
    /// </summary>
    private static string KeyOf(int row) => row.ToString();

    /// <summary>What one row draws: a line of the document, a line of the other one, a label, a folded
    /// run, or nothing.</summary>
    private VisualNode RowView(int row, CodeHighlighter highlighter, CodeHighlighter? fillerHighlighter,
        CodeMetrics metrics, ColorToken ink, IAppTheme theme)
    {
        var shown = RowAt(row);
        var key = KeyOf(row);
        if (shown.Kind == CodeRowKind.Line)
            return LineRow(Document, highlighter, shown.Line, metrics, ink, theme, selectable: true, key);
        if (shown.Kind == CodeRowKind.Placeholder) return PlaceholderRow(shown, metrics, theme, key);
        if (shown.SourceLine >= 0 && FillerDocument is { } fillers && fillerHighlighter is { } colours
            && shown.SourceLine < fillers.LineCount)
            return LineRow(fillers, colours, shown.SourceLine, metrics, ink, theme, selectable: false, key);
        return FillerRow(shown, metrics, theme, key);
    }

    /// <summary>A row that belongs to no line: padding, or what a label says is not there. Its wash is
    /// its own, since nothing is marked under it, and crosses the code, where a line is as wide as its text.</summary>
    private VisualNode FillerRow(CodeRow shown, CodeMetrics metrics, IAppTheme theme, string key)
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = metrics.LineHeight, Cross = CrossAlign.Center };
        if (shown.Label is { } label)
            row.Add(new Box(new BoxStyle { Padding = EdgeInsets.Symmetric(Space.S3, 0) }, Muted(label, metrics, theme)));
        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = metrics.LineHeight,
            Background = FillerColor,
        }, row) { Key = key };
    }

    /// <summary>A folded run, as one row that says what it hides and opens on a press.</summary>
    private VisualNode PlaceholderRow(CodeRow shown, CodeMetrics metrics, IAppTheme theme, string key)
    {
        // What it hides, in words, when the view that folded it said nothing: the row is a control,
        // and it was named with a mark that assistive tech cannot announce (a bare "⋯").
        var label = shown.Label ?? SdkStrings.HiddenLines(shown.Count);
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = metrics.LineHeight, Cross = CrossAlign.Center };
        row.Add(new Box(new BoxStyle { Padding = EdgeInsets.Symmetric(Space.S3, 0) },
            Muted(label, metrics, theme)));
        VisualNode box = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = metrics.LineHeight,
            Background = FillerColor,
        }, row) { Key = key };
        return OnPlaceholderPressed is { } pressed
            ? new Pressable(box, () => pressed(shown.Line), label: label) { Key = key }
            : box;
    }

    /// <summary>What a folded header shows after its text: <c>⋯</c>, or the region's own placeholder, a button that
    /// unfolds it.</summary>
    /// <summary>What a folded <paramref name="fold"/> shows after its header: its own placeholder, or <c>⋯</c>.</summary>
    private static string MarkerOf(CodeFold fold) => fold.Placeholder ?? "\u22EF";

    /// <summary>The room a marker takes besides its text: the gap before it and its padding on either side.</summary>
    private const float MarkerRoom = Space.S1 * 3;

    private VisualNode FoldMarker(CodeFold fold, CodeMetrics metrics, IAppTheme theme)
    {
        // The room before it is a box of its own: a box has no margin, and its padding would be inside the wash.
        var spaced = new Row(gap: 0) { Height = SizeValue.Fill, Cross = CrossAlign.Center };
        spaced.Add(Spacer.Fixed(Space.S1));
        spaced.Add(new Box(new BoxStyle
        {
            Padding = EdgeInsets.Symmetric(Space.S1, 0),
            Background = theme.Colors(Variant.Primary).Subtle,
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
        }, Muted(MarkerOf(fold), metrics, theme)));
        VisualNode marker = spaced;
        return OnFoldPressed is { } pressed
            ? new Pressable(marker, () => pressed(fold.StartLine),
                label: SdkStrings.UnfoldLines(FirstLineNumber + fold.StartLine, FirstLineNumber + fold.EndLine),
                expanded: false,
                // As the chevron: the keyboard stays with the code.
                canRequestFocus: false)
            : marker;
    }

    private VisualNode Muted(string text, CodeMetrics metrics, IAppTheme theme) =>
        new Text(text, TypeRole.LabelSmall, Inverse ? CodeInkMuted : theme.TextMuted, maxLines: 1)
        {
            Mono = true,
            StyleOverride = metrics.Style,
        };

    /// <summary>
    /// How wide the code is for a line whose text takes <paramref name="text"/>: the padding its row gives it on
    /// either side, and one column more, for the caret after its last character and for a face whose runs do not add
    /// up to a whole count of cells. Without the padding the widest line had less room than its text, and Photon,
    /// which cuts the texts of a row that does not fit, cut every run of it (#2589).
    /// </summary>
    private static float WidthFor(float text, CodeMetrics metrics) =>
        metrics.ContentLeft + text + metrics.ColumnWidth + metrics.ContentLeft;

    /// <summary>A line's row, kept while it says the same (<see cref="Memo"/>), as <see cref="GutterCell"/> is: the text, the
    /// tokens the highlighter holds for it, what is drawn over their colours, what a language service says inside it, and the
    /// marker of a folded header.</summary>
    private VisualNode LineRow(CodeDocument document, CodeHighlighter highlighter, int index, CodeMetrics metrics,
        ColorToken ink, IAppTheme theme, bool selectable, string? key)
    {
        var text = document.Line(index);
        var tokens = highlighter.TokensFor(document, index, ColorBrackets);
        // What each character is drawn in over its token's colour: a mark's own ink, a diff's changed word (#2435), and
        // over it the ink selected text takes, since the band under it may be opaque and glyphs in their usual colour
        // would vanish into it. Only the block's own lines are selected; a diff's filler lines are the other side's.
        var (inkAt, inks) = InksOn(selectable ? Decorations : FillerDecorations, selectable, index, text.Length, ink, theme);
        var fold = selectable && IsFolded(index) ? FoldAt(index) : null;
        // The block's own lines have its cells: one pinned over the code (#1126) is one too, and shows no selection.
        var own = ReferenceEquals(document, Document);
        // What a language service says inside it (#1124), which only whoever keeps the lines' cells hands: none is null.
        var hints = own && LineCells is { } kept && kept(index).Hints is { Count: > 0 } said ? said : null;
        var past = hints is null || !selectable ? null : InkPast(index, text.Length, theme);
        // Only a long line is asked for its cells here: the rest are drawn whole, and a row that is kept never needs them.
        var seen = text.Length <= LongLine ? null : SeenOf(own ? CellsOf(index) : FillerCellsOf(index), metrics);
        return new Memo(
            (text, tokens, (inkAt, inkAt is null ? null : inks), (fold, fold is null ? null : OnFoldPressed, FirstLineNumber),
                (hints, past), (metrics, ink, Inverse, TabSize), seen),
            () => LineRowAt(text, tokens, own ? CellsOf(index) : FillerCellsOf(index), seen, metrics, ink, theme, inkAt, inks,
                past, fold)) { Key = key };
    }

    private VisualNode LineRowAt(string text, IReadOnlyList<CodeToken> tokens, CodeLineCells cells,
        (int First, int Last)? seen, CodeMetrics metrics, ColorToken ink, IAppTheme theme, int[]? inkAt, List<ColorToken> inks,
        ColorToken? past, CodeFold? fold)
    {
        var lineHeight = metrics.LineHeight;
        // No numbers here: the gutter is a sibling of this whole column now (see Gutter), so a row
        // is CODE, and column zero is where the row begins. One box and one text in it: what each stretch of the line is
        // drawn in is a run of that text, which says its colour, and the weight or the slant of what
        // stands out in it, and nothing else (#3157, #3085).
        var row = new Row(gap: 0, padding: EdgeInsets.Symmetric(metrics.ContentLeft, 0))
        {
            Height = lineHeight,
            Cross = CrossAlign.Center,
        };
        var code = new CodeLineText(row, ink, metrics.Style);
        // The columns this row draws: the line's, or those of a long one in view, which stand where they would with the
        // rest before them.
        var at = seen is { } from ? cells.ColumnAt(from.First) : 0;
        var last = seen is { } to ? cells.ColumnAt(to.Last) : text.Length;
        if (at > 0) code.Place(Spacer.Fixed(CellsBefore(cells, at) * metrics.ColumnWidth));
        foreach (var token in tokens)
        {
            if (token.Start >= last) break;
            // A token is only a colour, and the TEXT says what is drawn: one that outlived its text
            // or overlaps the one before is cut to what is left of the line, so no character is
            // drawn twice and none past the end of its line.
            var start = Math.Clamp(token.Start, at, last);
            var end = Math.Clamp(token.End, start, last);
            if (start > at) AddStretch(code, cells, at, start, ink, metrics.Style, metrics, theme, inkAt, inks);
            AddStretch(code, cells, start, end, Inverse ? InverseCode(token.Kind, theme) : theme.Code(token.Kind),
                metrics.StyleOf(token.Kind), metrics, theme, inkAt, inks);
            at = end;
        }
        if (at < last)
            AddStretch(code, cells, at, last, ink, metrics.Style, metrics, theme, inkAt, inks);
        if (last == text.Length)
            foreach (var hint in cells.Hints)
                if (hint.Position.Column >= last) code.Place(HintView(hint, metrics, theme, past));
        // An empty line still needs its height, and a space is the cheapest way to say so.
        if (text.Length == 0) code.Write(" ", ink, metrics.Style);
        // A folded header says so after its text, as VS Code's inline marker does, and opens on a press (#1119).
        if (fold is { } hidden && last == text.Length) code.Place(FoldMarker(hidden, metrics, theme));
        code.End();

        // No wash here, not even for the active line: a row's background would paint OVER every mark
        // under it — the selection on the line you are on first of all. The active line's wash is the
        // first thing in the mark layer instead (see Build). On the INVERSE slab the theme's
        // light-mode tokens are near-white, which is why the slab has its own pair for it.
        return row;
    }

    /// <summary>The cells of the lines this build reads, by line: the line it draws and every mark on
    /// it read the same map, built once. A block is built anew with each build of what holds it.</summary>
    private readonly Dictionary<int, CodeLineCells> _cells = new();

    private CodeLineCells CellsOf(int line)
    {
        if (LineCells is { } kept) return kept(line);
        if (_cells.TryGetValue(line, out var cells)) return cells;
        cells = new CodeLineCells(Document.Line(line), TabSize);
        _cells[line] = cells;
        return cells;
    }

    /// <summary>The cells of the other document's lines this build draws, as <see cref="CellsOf"/>.</summary>
    private readonly Dictionary<int, CodeLineCells> _fillerCells = new();

    private CodeLineCells FillerCellsOf(int line)
    {
        if (_fillerCells.TryGetValue(line, out var cells)) return cells;
        cells = new CodeLineCells(FillerDocument!.Line(line), TabSize);
        _fillerCells[line] = cells;
        return cells;
    }

    /// <summary>The most guides a line is drawn with. An indentation past them is a table or a drawing, and no block.</summary>
    private const int MostGuides = 32;

    /// <summary>
    /// The indentation guides of the rows from <paramref name="first"/> to <paramref name="last"/> (#1125): one box for
    /// each unbroken run of a guide, over the caret's line and under the selection and every mark on the text, and the one of
    /// <see cref="ActiveGuideLine"/>'s block in a stronger ink.
    /// </summary>
    private void AddGuides(Stack marks, CodeMetrics metrics, IAppTheme theme, int first, int last, int firstLine, int lastLine)
    {
        var guides = IndentGuides ?? new CodeIndentGuides(Document, Language);
        var active = ActiveGuideLine is { } line ? guides.Around(line, firstLine, lastLine) : null;
        for (var level = 1; level <= MostGuides; level++)
        {
            var drawn = false;
            var from = -1;
            var stronger = false;
            for (var row = first; row <= last + 1; row++)
            {
                var of = row <= last && RowAt(row) is { Kind: CodeRowKind.Line } shown ? shown.Line : -1;
                var stands = of >= 0 && guides.LevelOf(of) >= level;
                var isActive = stands && active is { } around && around.Level == level && of >= around.FirstLine
                    && of <= around.LastLine;
                if (from >= 0 && (!stands || isActive != stronger))
                {
                    marks.Add(GuideAt(level, from, row, stronger, metrics, theme));
                    drawn = true;
                    from = -1;
                }
                if (!stands || from >= 0) continue;
                from = row;
                stronger = isActive;
            }
            if (!drawn) return;
        }
    }

    /// <summary>The guide of <paramref name="level"/> over the rows from <paramref name="from"/> up to
    /// <paramref name="to"/>, on a whole dp, so a line one dp wide is not spread over two.</summary>
    private Positioned GuideAt(int level, int from, int to, bool stronger, CodeMetrics metrics, IAppTheme theme)
    {
        return new Positioned(new Box(new BoxStyle
        {
            Width = 1,
            Height = (to - from) * metrics.LineHeight,
            Background = OnSurface(stronger ? theme.TextMuted : theme.BorderStrong),
        }), top: metrics.ContentTop + from * metrics.LineHeight,
            start: MathF.Round(metrics.ContentLeft + (level - 1) * TabSize * metrics.ColumnWidth));
    }

    /// <summary><paramref name="ink"/> as it is on the block's surface: a slab that is dark in both modes takes the dark
    /// one's.</summary>
    internal ColorToken OnSurface(ColorToken ink) => Inverse ? new ColorToken(ink.Dark, ink.Dark) : ink;

    /// <summary>How many rows the block draws: a row per line, until <see cref="Rows"/> says otherwise.</summary>
    private int RowCount => Rows?.RowCount ?? Document.LineCount;

    private CodeRow RowAt(int row) => Rows is { } rows ? rows.RowAt(row) : new CodeRow(CodeRowKind.Line, row);

    private int RowOf(int line) => Rows?.RowOf(line) ?? line;

    /// <summary>Whether <paramref name="line"/> has a row of its own, which a folded one has not.</summary>
    private bool Shows(int line) => Rows?.IsVisible(line) ?? true;

    /// <summary>The first and last line of the document the rows from <paramref name="first"/> to
    /// <paramref name="last"/> hold: the lines anything is marked on.</summary>
    private (int First, int Last) LinesIn(int first, int last) => Rows?.LinesIn(first, last) ?? (first, last);

    /// <summary>The first and last row this block builds (see <see cref="WindowOf"/>).</summary>
    private (int First, int Last) Window(float lineHeight) =>
        WindowOf(RowCount, lineHeight, ViewportOffset, ViewportHeight);

    /// <summary>
    /// The first and last line to BUILD, of <paramref name="lineCount"/> lines scrolled
    /// <paramref name="offset"/> into a viewport <paramref name="viewportHeight"/> tall. With no
    /// viewport the answer is "all of them", which is right for a snippet. A component that scrolls its code
    /// always has one, measured or taken for (<see cref="ViewportOf"/>).
    /// An editor asks it too, for the only lines it measures anything on: the selection's bands and
    /// the matches in view.
    /// </summary>
    internal static (int First, int Last) WindowOf(int lineCount, float lineHeight, float offset, float viewportHeight)
    {
        if (viewportHeight <= 0 || lineHeight <= 0) return (0, lineCount - 1);
        // Never past the rows there are: a fold that leaves fewer rows than the scroll had passed (#1119) would
        // otherwise build none, before the view, clamped by its own layout, says where it stands.
        offset = MathF.Min(offset, MathF.Max(0, lineCount * lineHeight - viewportHeight));
        const int margin = 8;   // a scroll of one line builds nothing
        var first = Math.Max(0, (int)MathF.Floor(offset / lineHeight) - margin);
        var visible = (int)MathF.Ceiling(viewportHeight / lineHeight) + margin * 2;
        return (first, Math.Min(lineCount - 1, first + visible));
    }

    /// <summary>The longest line drawn whole in a view that says where it stands across, in characters and in cells: more than most
    /// screens show, so sliding ordinary code across builds nothing.</summary>
    internal const int LongLine = 512;

    /// <summary>How many cells of a longer line are drawn before layout has said how wide the view is, on the first frame and
    /// in the page a server writes: a screen of 8K at the code's own size, as <see cref="TallestViewport"/> is down.</summary>
    private const int CellsOfTheWidestView = 1024;

    /// <summary>The first cell a view <paramref name="left"/> across builds of a long line: a margin before it at least, and
    /// a whole number of margins from the line's start, so a slide builds again once in a margin.</summary>
    private static int FirstCellFrom(float left, float columnWidth) =>
        columnWidth <= 0 ? 0 : Math.Max(0, (int)MathF.Floor(left / columnWidth / AcrossMargin) - 1) * AcrossMargin;

    private const int AcrossMargin = 64;

    /// <summary>Whether a view slid from one place across to another shows columns it had not built, of code whose
    /// <paramref name="widest"/> line is that many cells wide. Ordinary code is built whole, and a slide builds nothing.</summary>
    internal static bool ShowsOtherColumns(int widest, float from, float to, float columnWidth) =>
        widest > LongLine && FirstCellFrom(from, columnWidth) != FirstCellFrom(to, columnWidth);

    /// <summary>The cells this block builds of the line <paramref name="cells"/> maps. Null: all of them. A line of many
    /// characters on few cells, as one of combining marks is, is drawn whole: a slide asks how many cells the code is wide
    /// (<see cref="ShowsOtherColumns"/>), and would never come back for the rest of it.</summary>
    private (int First, int Last)? SeenOf(CodeLineCells cells, CodeMetrics metrics)
    {
        if (cells.Text.Length <= LongLine || cells.Width <= LongLine || ViewportLeft is not { } left) return null;
        var first = FirstCellFrom(left, metrics.ColumnWidth);
        // The margin before the view is one to two of them, so three past its width leave one after it.
        return (first, first + (ViewportWidth <= 0 || metrics.ColumnWidth <= 0
            ? CellsOfTheWidestView
            : (int)MathF.Ceiling(ViewportWidth / metrics.ColumnWidth) + 3 * AcrossMargin));
    }

    /// <summary>
    /// The tallest a viewport is taken for before layout has said how tall it is, in dp: a screen of 8K at its own size,
    /// taller than one of 4K stood on its side. What is built for it is what nobody sees, a frame's worth, and a window
    /// taller still has the rest a frame later.
    /// </summary>
    internal const float TallestViewport = 4320;

    /// <summary>
    /// How tall to take a viewport for: as layout <paramref name="measured"/> it, and before it has, on the first frame and
    /// in the page a server writes, as tall as it can turn out to be, which is what its component states of it, a fixed
    /// <paramref name="height"/> or a <paramref name="maxHeight"/>, and never over <see cref="TallestViewport"/>. The first
    /// frame built the whole file, and one of 20,000 lines took seconds to open (#2808).
    /// </summary>
    internal static float ViewportOf(float measured, SizeValue height, float maxHeight)
    {
        if (measured > 0) return measured;
        var tallest = TallestViewport;
        if (height.Kind == SizeKind.Fixed) tallest = MathF.Min(tallest, height.Value);
        if (maxHeight > 0) tallest = MathF.Min(tallest, maxHeight);
        return MathF.Max(1, tallest);
    }

    /// <summary>The passes of the mark layer, bottom first: a changed line's wash, then the washes of
    /// ranges (matches, a diff's words), then the outlines and the lines under and through the text.
    /// The caret's line lies between the first two, and the selection between the last two.</summary>
    private const int LinePass = 0;
    private const int HighlightPass = 1;
    private const int OutlinePass = 2;

    private static int PassOf(CodeDecorationKind kind) => kind switch
    {
        CodeDecorationKind.Line => LinePass,
        CodeDecorationKind.Highlight => HighlightPass,
        _ => OutlinePass,
    };

    /// <summary>
    /// One pass of the mark layer: the decorations of <paramref name="pass"/> on the lines the window
    /// holds, then the filler decorations of the same pass on the rows the window draws the other
    /// document's lines on.
    /// </summary>
    private void AddMarks(Stack marks, int pass, CodeMetrics metrics, IAppTheme theme, int first, int last,
        int firstLine, int lastLine, SizeValue width)
    {
        foreach (var decoration in Decorations)
        {
            if (PassOf(decoration.Kind) != pass) continue;
            foreach (var mark in Marks(decoration, Document, line => CellsOf(line),
                         line => Shows(line) ? RowOf(line) : -1, firstLine, lastLine, metrics, theme, width))
                marks.Add(mark);
        }
        if (FillerDocument is not { } fillers || FillerDecorations.Count == 0) return;

        // The other document's lines this window draws, and the row each is drawn on.
        var sources = new List<int>();
        var rows = new List<int>();
        var lowest = int.MaxValue;
        var highest = -1;
        for (var row = first; row <= last; row++)
        {
            var shown = RowAt(row);
            if (shown.Kind != CodeRowKind.Filler || shown.SourceLine < 0) continue;
            sources.Add(shown.SourceLine);
            rows.Add(row);
            lowest = Math.Min(lowest, shown.SourceLine);
            highest = Math.Max(highest, shown.SourceLine);
        }
        if (sources.Count == 0) return;
        foreach (var decoration in FillerDecorations)
        {
            if (PassOf(decoration.Kind) != pass) continue;
            foreach (var mark in Marks(decoration, fillers, line => FillerCellsOf(line),
                         line => RowOfSource(sources, rows, line), lowest, highest, metrics, theme, width))
                marks.Add(mark);
        }
    }

    /// <summary>The row the window draws the other document's <paramref name="line"/> on, or -1.</summary>
    private static int RowOfSource(List<int> sources, List<int> rows, int line)
    {
        for (var i = 0; i < sources.Count; i++)
            if (sources[i] == line) return rows[i];
        return -1;
    }

    /// <summary>
    /// One decoration as positioned rectangles — one per line it spans, like the selection band, and
    /// for the same reason: a single rectangle over a multi-line range would cover the indentation
    /// of lines the range never touched. Each line is drawn on the row <paramref name="rowOf"/> says,
    /// and not at all when it says -1 (a line a fold hides).
    /// </summary>
    private IEnumerable<VisualNode> Marks(CodeDecoration decoration, CodeDocument document,
        Func<int, CodeLineCells> cellsOf, Func<int, int> rowOf, int first, int last, CodeMetrics metrics,
        IAppTheme theme, SizeValue rowWidth)
    {
        var start = document.Clamp(decoration.Range.Start);
        var end = document.Clamp(decoration.Range.End);
        var color = decoration.Color ?? DefaultColor(decoration.Kind, theme);
        if (Inverse) color = new ColorToken(color.Dark, color.Dark);
        var whole = decoration.Kind == CodeDecorationKind.Line;
        // A line wash takes every line the range touches, and not a last one it only reaches at its
        // first column: a range of whole lines ends where the next one starts.
        var lastTouched = whole && end.Line > start.Line && end.Column == 0 ? end.Line - 1 : end.Line;

        // Only the lines the window builds: a mark on a line nobody can see is a box and a map of
        // its line for nothing, and a search over a long file marked every line of it each build.
        for (var line = Math.Max(start.Line, first); line <= Math.Min(lastTouched, last); line++)
        {
            var row = rowOf(line);
            if (row < 0) continue;
            var top = metrics.ContentTop + row * metrics.LineHeight;
            if (whole)
            {
                // The whole row, as wide as the code: a line a diff added or removed.
                yield return new Positioned(new Box(new BoxStyle
                {
                    Width = rowWidth, Height = metrics.LineHeight, Background = color,
                }), top: top, start: 0);
                continue;
            }

            // What stands on columns has no place before they are measured: every one of them is the line's start there.
            if (!metrics.Measured) continue;
            var from = line == start.Line ? start.Column : 0;
            var to = line == end.Line ? end.Column : document.Line(line).Length;
            // A problem of no width is drawn under the cell where it stands, the character there or
            // the cell after a line's end, an empty line's included: a mark of no width says nothing.
            var point = start == end
                && decoration.Kind is CodeDecorationKind.Squiggle or CodeDecorationKind.Dots;
            if (to <= from && !point) continue;

            // Through the line's CELLS, the way the engine places its caret: a match after a tab
            // or across a wide character is drawn where the characters are, and what a language service says
            // at either end of it is no part of it (#1124). Past the line's end a problem is where the caret is.
            var cells = cellsOf(line);
            var ended = from >= document.Line(line).Length;
            var at = point && ended ? cells.CellOf(from) : cells.StartOf(from);
            var until = point ? at + Math.Max(1, ended ? 0 : cells.EndOf(from + 1) - at) : cells.EndOf(to);
            // Nor one across from the view on a line drawn in part: a search in a file of one line marks every match in it.
            if (SeenOf(cells, metrics) is { } seen && (until < seen.First || at > seen.Last)) continue;
            var left = metrics.ContentLeft + at * metrics.ColumnWidth;
            var width = (until - at) * metrics.ColumnWidth;
            // A mark of no width draws nothing: a range of characters that take no cell (a combining mark) has nowhere to
            // be drawn. A wave refused one (#1367).
            if (width <= 0 && decoration.Kind is not CodeDecorationKind.Dots) continue;

            yield return decoration.Kind switch
            {
                // A box AROUND the range: what a matching bracket wears, because a wash would hide
                // the character the box is pointing at.
                CodeDecorationKind.Outline => new Positioned(new Box(new BoxStyle
                {
                    Width = width, Height = metrics.LineHeight,
                    Border = new Border(1, color),
                    CornerRadius = new CornerRadii(2),
                }), top: top, start: left),

                // A WAVE under the range: a problem, in its severity's colour, as Flutter's spell check
                // underlines a word with TextDecorationStyle.wavy. A stroked path both realizers draw.
                CodeDecorationKind.Squiggle => new Positioned(Wave(width, color),
                    top: top + metrics.LineHeight - WaveHeight, start: left),

                // Three dots under the range's first characters: a hint.
                CodeDecorationKind.Dots => new Positioned(new Drawing(HintDots, HintDots.Width, HintDots.Height, color),
                    top: top + metrics.LineHeight - HintDots.Height, start: left),

                // A line THROUGH it — deleted in a diff, unreachable code.
                CodeDecorationKind.Strike => new Positioned(new Box(new BoxStyle
                {
                    Width = width, Height = 1, Background = color,
                }), top: top + metrics.LineHeight / 2, start: left),

                // A thin line UNDER it in the code's own ink — text an input method is composing.
                CodeDecorationKind.Underline => new Positioned(new Box(new BoxStyle
                {
                    Width = width, Height = 1, Background = color,
                }), top: top + metrics.LineHeight - 2, start: left),

                _ => new Positioned(new Box(new BoxStyle
                {
                    Width = width, Height = metrics.LineHeight, Background = color,
                    CornerRadius = new CornerRadii(2),
                }), top: top, start: left),
            };
        }
    }

    private ColorToken DefaultColor(CodeDecorationKind kind, IAppTheme theme) => kind switch
    {
        CodeDecorationKind.Squiggle => theme.Colors(Variant.Destructive).Base,
        CodeDecorationKind.Outline => theme.BorderStrong,
        CodeDecorationKind.Strike => theme.TextMuted,
        CodeDecorationKind.Underline => InkFor(Inverse, theme),
        CodeDecorationKind.Line => theme.Colors(Variant.Primary).Subtle,
        CodeDecorationKind.Dots => theme.TextMuted,
        _ => theme.Colors(Variant.Warning).Subtle,
    };

    /// <summary>How tall a problem's wave is, and how long one of its periods.</summary>
    private const float WaveHeight = 4;
    private const int WavePeriod = 4;

    /// <summary>
    /// The wave a problem is underlined with, <paramref name="width"/> wide: a stroked zigzag of one
    /// period every <see cref="WavePeriod"/> dp, in <paramref name="color"/>. The path is written in whole
    /// numbers alone: it is text both realizers parse, and a decimal comma would split a number in two.
    /// </summary>
    private static VisualNode Wave(float width, ColorToken color)
    {
        var path = new System.Text.StringBuilder("M0 2");
        for (var x = 0; x < width; x += WavePeriod)
            path.Append(" L").Append(x + WavePeriod / 2).Append(" 0 L").Append(x + WavePeriod).Append(" 2");
        var wave = new VectorDrawing(0, -1, width, WaveHeight,
            [new VectorShape(path.ToString(), VectorPaint.None, VectorPaint.Inherit, 1)]);
        return new Drawing(wave, width, WaveHeight, color);
    }

    /// <summary>A hint's three dots, 8 by 2 dp.</summary>
    private static readonly VectorDrawing HintDots = new(0, 0, 8, 2,
    [
        new VectorShape("M0.2 1a0.8 0.8 0 1 0 1.6 0a0.8 0.8 0 1 0 -1.6 0" +
            "M3.2 1a0.8 0.8 0 1 0 1.6 0a0.8 0.8 0 1 0 -1.6 0" +
            "M6.2 1a0.8 0.8 0 1 0 1.6 0a0.8 0.8 0 1 0 -1.6 0", VectorPaint.Inherit),
    ]);

    /// <summary>
    /// The columns from <paramref name="from"/> up to <paramref name="to"/>, drawn on the cells the
    /// engine counts (<see cref="CodeLineCells"/>): a tab as the spaces up to its stop, and what takes more than
    /// one cell an element in a box as wide as its cells (<see cref="AddWide"/>), so a fallback font's advance cannot
    /// move the rest of the line off the grid the caret is placed on. Everything else goes out as one run. An element split
    /// by a token boundary is drawn with the span it BEGINS in.
    /// <para>
    /// With no column measured, as on a server, there is no grid to hold anything to, and a wide element goes in the run
    /// too: its box would be 0 wide, and nothing in it would show until the page measured.
    /// </para>
    /// </summary>
    private void AddSpan(CodeLineText code, CodeLineCells cells, int from, int to, ColorToken color,
        TypeStyle style, float columnWidth)
    {
        if (to <= from) return;
        var run = "";
        for (var i = cells.IndexOf(from); i < cells.Count; i++)
        {
            var element = cells.ElementAt(i);
            if (element.Start >= to) break;
            if (element.Start < from) continue;
            var text = cells.Text.Substring(element.Start, element.End - element.Start);
            if (text == "\t")
            {
                for (var space = 0; space < element.Width; space++) run += " ";
            }
            else if (element.Width > 1 && columnWidth > 0)
            {
                code.Write(run, color, style);
                run = "";
                i = AddWide(code, cells, i, to, color, style, columnWidth);
            }
            else run += text;
        }
        code.Write(run, color, style);
    }

    /// <summary>
    /// Draws the element at <paramref name="index"/>, which takes more than one cell, and the letters after it that can go
    /// with it, and answers with the last one drawn.
    /// <para>
    /// Letters of two cells go as ONE text (<see cref="AddSpaced"/>). A box and a text for each was three nodes a character,
    /// laid out and painted at every frame, and a page of Chinese scrolled at a fifth of the speed of one in Latin letters
    /// (#2932). One space suits letters of one advance, and a line of Japanese may take its kanji from one font and its kana
    /// from another, so letters that do not fit as one text go as one for each stretch of an advance. What still does not
    /// stand on its cells keeps a box an element, and so does every letter on a target that spaces none, where nothing is
    /// measured to find that out again.
    /// </para>
    /// </summary>
    private int AddWide(CodeLineText code, CodeLineCells cells, int index, int to, ColorToken color, TypeStyle style, float columnWidth)
    {
        var last = index;
        if (IsWideLetter(cells, index) && SpacesLetters(style))
        {
            while (last + 1 < cells.Count && last - index + 1 < MostWideLetters && cells.ElementAt(last + 1).Start < to
                && IsWideLetter(cells, last + 1)) last++;
        }
        if (last == index)
        {
            AddBoxed(code, cells, index, color, style, columnWidth);
            return last;
        }
        if (AddSpaced(code, cells, index, last, color, style, columnWidth)) return last;

        var from = index;
        var advance = _measure!(TextOf(cells, index), style);
        for (var i = index + 1; i <= last + 1; i++)
        {
            var next = i > last ? -1 : _measure!(TextOf(cells, i), style);
            if (next == advance) continue;
            // All of one advance is the text that was measured already.
            if ((from == index && i > last) || !AddSpaced(code, cells, from, i - 1, color, style, columnWidth))
                for (var each = from; each < i; each++) AddBoxed(code, cells, each, color, style, columnWidth);
            from = i;
            advance = next;
        }
        return last;
    }

    /// <summary>
    /// Draws the letters from <paramref name="from"/> to <paramref name="last"/> as one text, with the space between them that
    /// puts each on its cells, in a box as wide as all of them. The text is measured as it will be drawn, and where that is
    /// not the cells it stands on nothing is drawn, and the answer is false.
    /// </summary>
    private bool AddSpaced(CodeLineText code, CodeLineCells cells, int from, int last, ColorToken color, TypeStyle style, float columnWidth)
    {
        if (last == from) return false;
        var start = cells.ElementAt(from).Start;
        var letters = cells.Text.Substring(start, cells.ElementAt(last).End - start);
        var width = 2 * letters.Length * columnWidth;
        var spaced = style with { Tracking = SpaceBetween(letters, width, style) };
        if (MathF.Abs(_measure!(letters, spaced) - width) > letters.Length * SpaceStep + 0.1f) return false;
        code.Place(new Box(new BoxStyle { Width = width }, CodeLineText.TextOf(letters, color, spaced)));
        return true;
    }

    /// <summary>Draws the element at <paramref name="index"/> in a box as wide as its cells.</summary>
    private static void AddBoxed(CodeLineText code, CodeLineCells cells, int index, ColorToken color, TypeStyle style, float columnWidth) =>
        code.Place(new Box(new BoxStyle { Width = cells.ElementAt(index).Width * columnWidth }, CodeLineText.TextOf(TextOf(cells, index), color, style)));

    /// <summary>The text of the element at <paramref name="index"/>.</summary>
    private static string TextOf(CodeLineCells cells, int index)
    {
        var element = cells.ElementAt(index);
        return cells.Text.Substring(element.Start, element.End - element.Start);
    }

    /// <summary>
    /// The space after each of <paramref name="letters"/> that spreads them over <paramref name="width"/>, by the advance of
    /// the first one. It is a whole number of the hundredths a page writes, and rounded DOWN, so that the text is never a
    /// hair wider than its box, where its end would be cut.
    /// </summary>
    private float SpaceBetween(string letters, float width, TypeStyle style)
    {
        var advance = _measure!(letters.Substring(0, 1), style);
        return MathF.Floor(((width - SpaceStep) / letters.Length - advance) / SpaceStep) * SpaceStep;
    }

    /// <summary>Whether the element at <paramref name="index"/> is one letter that takes two cells: an ideograph, a kana or a
    /// Hangul syllable, whose advance does not depend on its neighbours. A browser sets wide PUNCTUATION closer by what is
    /// beside it, and an emoji is drawn from another font.</summary>
    private static bool IsWideLetter(CodeLineCells cells, int index)
    {
        var element = cells.ElementAt(index);
        return element.Width == 2 && element.End - element.Start == 1 && char.IsLetter(cells.Text[element.Start]);
    }

    /// <summary>The finest space a page is written with, in dp.</summary>
    private const float SpaceStep = 0.01f;

    /// <summary>The most letters one text of <see cref="AddWide"/> holds. Each can stand off its cells by a
    /// <see cref="SpaceStep"/> more than the one before it, and the next text starts on its cells again.</summary>
    private const int MostWideLetters = 32;

    /// <summary>The measurer of the context this block builds in.</summary>
    private Func<string, TypeStyle, float>? _measure;

    /// <summary>
    /// Whether this target puts a text's <see cref="TypeStyle.Tracking"/> between its letters, asked of its measurer once a
    /// build. Where it does not, no text can be spaced onto its cells, and asking that of every run measured each letter of a
    /// view at every build, for the boxes it draws anyway (review of #2932).
    /// </summary>
    private bool SpacesLetters(TypeStyle style)
    {
        _spacesLetters ??= _measure!("00", style with { Tracking = style.Tracking + 1 }) > _measure!("00", style);
        return _spacesLetters.Value;
    }

    private bool? _spacesLetters;

    /// <summary>
    /// The stretches of <paramref name="line"/> the selections cover, each from the column it starts at to
    /// the one it ends at, in order, and the ink their glyphs take; none, in <paramref name="ink"/>, when
    /// the line is not the block's own (<paramref name="selectable"/>), nothing on it is selected or the
    /// theme recolours nothing. On the dark slab the DARK half of the theme's colour is used in both modes,
    /// as the band's is (see <see cref="SelectionFor"/>).
    /// </summary>
    private (List<(int From, int To)> Stretches, ColorToken Ink) SelectedOn(bool selectable, int line, int length,
        ColorToken ink, IAppTheme theme)
    {
        var stretches = new List<(int From, int To)>();
        if (!selectable || theme.OnSelection is not { } on) return (stretches, ink);
        foreach (var selection in Selections)
        {
            if (selection.IsEmpty) continue;
            var start = selection.Start;
            var end = selection.End;
            if (line < start.Line || line > end.Line) continue;
            stretches.Add((line == start.Line ? start.Column : 0, line == end.Line ? end.Column : length));
        }
        return (stretches, SelectedInk(on));
    }

    private ColorToken SelectedInk(ColorToken on) => Inverse ? new ColorToken(on.Dark, on.Dark) : on;

    /// <summary>The ink of what is said past the last character of <paramref name="line"/>, when a selection that covers that
    /// character goes on to the next line, so its band lies under it too; null when none does or the theme recolours
    /// nothing.</summary>
    private ColorToken? InkPast(int line, int length, IAppTheme theme)
    {
        if (length == 0 || theme.OnSelection is not { } on) return null;
        foreach (var selection in Selections)
            if (selection.Start < new CodePosition(line, length) && selection.End.Line > line) return SelectedInk(on);
        return null;
    }

    /// <summary>
    /// What each character of <paramref name="line"/> is drawn in over its token's colour, as an index into the inks
    /// it answers with, 0 keeping the token's own; no indexes at all when every character keeps it. A mark that says
    /// its ink comes first (a diff's changed word, #2435), and the selection over it, whose band is drawn above every
    /// wash.
    /// </summary>
    private (int[]? At, List<ColorToken> Inks) InksOn(IReadOnlyList<CodeDecoration> decorations, bool selectable,
        int line, int length, ColorToken ink, IAppTheme theme)
    {
        var inks = new List<ColorToken> { ink };
        var covered = new List<(int From, int To, ColorToken Ink)>();
        foreach (var decoration in decorations)
        {
            if (decoration.Ink is not { } own) continue;
            var start = decoration.Range.Start;
            var end = decoration.Range.End;
            if (line < start.Line || line > end.Line) continue;
            // On the inverse slab the dark half in both modes, as every other colour of the block there.
            covered.Add((line == start.Line ? start.Column : 0, line == end.Line ? end.Column : length,
                Inverse ? new ColorToken(own.Dark, own.Dark) : own));
        }
        var (selected, selectedInk) = SelectedOn(selectable, line, length, ink, theme);
        foreach (var stretch in selected) covered.Add((stretch.From, stretch.To, selectedInk));
        if (covered.Count == 0) return (null, inks);

        var at = new int[length];
        foreach (var stretch in covered)
        {
            inks.Add(stretch.Ink);
            var from = Math.Clamp(stretch.From, 0, length);
            var to = Math.Clamp(stretch.To, from, length);
            for (var i = from; i < to; i++) at[i] = inks.Count - 1;
        }
        return (at, inks);
    }

    /// <summary><see cref="AddSpan"/> for [<paramref name="from"/>, <paramref name="to"/>), each run of characters
    /// <paramref name="inkAt"/> gives one ink drawn in it, and the rest in <paramref name="color"/>.</summary>
    private void AddSpans(CodeLineText code, CodeLineCells cells, int from, int to, ColorToken color, TypeStyle style,
        float columnWidth, int[]? inkAt, List<ColorToken> inks)
    {
        if (inkAt is null)
        {
            AddSpan(code, cells, from, to, color, style, columnWidth);
            return;
        }
        var at = from;
        while (at < to)
        {
            var index = inkAt[at];
            var end = at + 1;
            while (end < to && inkAt[end] == index) end++;
            AddSpan(code, cells, at, end, index == 0 ? color : inks[index], style, columnWidth);
            at = end;
        }
    }

    /// <summary>How many cells the line takes before what is drawn from <paramref name="column"/> on, which begins with what a
    /// language service says at that column (#1124).</summary>
    private static int CellsBefore(CodeLineCells cells, int column)
    {
        var before = cells.StartOf(column);
        foreach (var hint in cells.Hints)
            if (hint.Position.Column == column) before -= hint.Cells;
        return before;
    }

    /// <summary>The columns from <paramref name="from"/> up to <paramref name="to"/> in <paramref name="color"/> and
    /// <paramref name="style"/>, and what a language service says inside them, each before the character it stands at
    /// (#1124).</summary>
    private void AddStretch(CodeLineText code, CodeLineCells cells, int from, int to, ColorToken color, TypeStyle style,
        CodeMetrics metrics, IAppTheme theme, int[]? inkAt, List<ColorToken> inks)
    {
        var at = from;
        foreach (var hint in cells.Hints)
        {
            var column = hint.Position.Column;
            if (column < from || column >= to) continue;
            if (column > at) AddSpans(code, cells, at, column, color, style, metrics.ColumnWidth, inkAt, inks);
            // Between two characters the selection covers it is covered too, and written as they are.
            var ink = inkAt is not null && column > 0 && inkAt[column - 1] == inkAt[column] ? inkAt[column] : 0;
            code.Place(HintView(hint, metrics, theme, ink == 0 ? null : inks[ink]));
            at = column;
        }
        AddSpans(code, cells, at, to, color, style, metrics.ColumnWidth, inkAt, inks);
    }

    /// <summary>
    /// What a language service says inside a line, on the cells the engine counts for it: its label a little smaller than
    /// the code and in the quiet ink, on a wash of its own, which is how it reads as nobody's text. A mark that covers it
    /// gives it <paramref name="ink"/>.
    /// </summary>
    private VisualNode HintView(CodeInlayHint hint, CodeMetrics metrics, IAppTheme theme, ColorToken? ink)
    {
        var quiet = Inverse ? CodeInkMuted : theme.TextSecondary;
        var style = metrics.Style with { Size = metrics.Style.Size * CodeInlayHint.TextScale };
        var label = new Row(gap: 0) { Height = SizeValue.Fill, Cross = CrossAlign.Center, Main = MainAlign.Center };
        label.Add(CodeLineText.TextOf(hint.Label, ink ?? quiet, style));
        return new Box(new BoxStyle
        {
            Width = hint.Cells * metrics.ColumnWidth,
            Height = SizeValue.Fill,
            Padding = new EdgeInsets(hint.SpaceBefore ? metrics.ColumnWidth : 0, 0, hint.SpaceAfter ? metrics.ColumnWidth : 0, 0),
        }, new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = quiet.WithOpacity(HintWash),
            CornerRadius = new CornerRadii(theme.Shape(ShapeScale.Small)),
        }, label));
    }

    /// <summary>How much of the quiet ink a hint's wash is. The ink is read over it, so it is as light as it can be
    /// seen.</summary>
    private const float HintWash = 0.08f;

    private CodeGutterMarker? MarkerFor(int line)
    {
        foreach (var marker in GutterMarkers)
            if (marker.Line == line) return marker;
        return null;
    }

    private ColorToken GutterColor(CodeGutterKind kind, IAppTheme theme)
    {
        var token = GutterToken(kind, theme);
        // The DARK half in both modes on the inverse slab, for the same reason the tokens use it.
        return Inverse ? new ColorToken(token.Dark, token.Dark) : token;
    }

    private static ColorToken GutterToken(CodeGutterKind kind, IAppTheme theme) => kind switch
    {
        CodeGutterKind.Breakpoint => theme.Colors(Variant.Destructive).Base,
        CodeGutterKind.BreakpointDisabled => theme.BorderStrong,
        CodeGutterKind.Error => theme.Colors(Variant.Destructive).Base,
        CodeGutterKind.Warning => theme.Colors(Variant.Warning).Base,
        CodeGutterKind.Added => theme.Colors(Variant.Success).Base,
        CodeGutterKind.Modified => theme.Colors(Variant.Info).Base,
        CodeGutterKind.Removed => theme.Colors(Variant.Destructive).Subtle,
        _ => theme.Colors(Variant.Primary).Base,
    };

    /// <summary>
    /// The slab and its ink are FIXED colours, not tokens: a code figure in documentation reads the
    /// same in both modes, which is exactly why a design puts one there.
    /// </summary>
    private static readonly ColorToken CodeSlab = new(new Color(0x10, 0x14, 0x18, 0xFF));
    private static readonly ColorToken CodeInk = new(new Color(0xC9, 0xD4, 0xDE, 0xFF));
    private static readonly ColorToken CodeInkMuted = new(new Color(0x7C, 0x8A, 0x99, 0xFF));

    /// <summary>The slab, one shade lighter — the caret's line.</summary>
    private static readonly ColorToken CodeSlabActive = new(new Color(0x1B, 0x22, 0x2B, 0xFF));

    /// <summary>
    /// The ink this block writes with. The CARET has to be the same ink — on an inverse slab the
    /// theme's text colour is the slab's own darkness, and a caret painted with it is invisible on
    /// exactly the surface people type into. So the editor asks here instead of asking the theme.
    /// </summary>
    public static ColorToken InkFor(bool inverse, IAppTheme theme) =>
        inverse ? CodeInk : theme.TextPrimary;

    /// <summary>The selection band's colour: the theme's <see cref="IAppTheme.Selection"/>, a wash
    /// under the text, so it only has to be seen, never read through. By the same rule as the ink, on
    /// the dark slab its DARK half is used in both modes (see <see cref="InverseCode"/>).</summary>
    public static ColorToken SelectionFor(bool inverse, IAppTheme theme) =>
        inverse ? new ColorToken(theme.Selection.Dark, theme.Selection.Dark) : theme.Selection;

    /// <summary>The wash under a place of the name at the caret (#1121): a neutral one where it is read or only stands,
    /// and the accent's where it is written. Each is as light as it can be seen, since names are read through it: at
    /// 12% and 9% of the SDK's own theme a type's ink keeps 4.5 to 1 on the slab and on the caret's line. The dark
    /// slab takes the dark half in both modes, as the selection does.</summary>
    internal static ColorToken OccurrenceFor(bool inverse, IAppTheme theme, CodeOccurrenceKind kind)
    {
        var wash = kind == CodeOccurrenceKind.Write
            ? theme.Colors(Variant.Primary).Base.WithOpacity(0.09f)
            : theme.TextMuted.WithOpacity(0.12f);
        return inverse ? new ColorToken(wash.Dark, wash.Dark) : wash;
    }

    /// <summary>The slab under the code — asked for by the same editor that asks for the ink, for
    /// the same reason: when the block is bare content the frame is built outside it, and a frame
    /// painted from the page's theme is the wrong colour on exactly the inverse slab.</summary>
    public static ColorToken SurfaceFor(bool inverse, IAppTheme theme) =>
        inverse ? CodeSlab : theme.SurfaceSubtle;

    /// <summary>On the dark slab the theme's light-mode colours would vanish, so the DARK half of
    /// each token is used in both modes.</summary>
    private static ColorToken InverseCode(CodeTokenKind kind, IAppTheme theme)
    {
        var token = theme.Code(kind);
        return new ColorToken(token.Dark, token.Dark);
    }
}
