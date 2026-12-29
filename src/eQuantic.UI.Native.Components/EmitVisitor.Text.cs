using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Everything whose pixels are glyphs: the three nodes that carry text, and the raster,
/// caret, selection and placeholder machinery they share.
/// </summary>
internal sealed partial class EmitVisitor
{
    private void EmitTextNode(Text text, EmitState s)
    {
        // Under the look the boxes above it state (#1577), the one the measure pass measured it in.
        var align = text.Under(s.Content).Align;
        EmitText(s.Node, text, s.Content, s.Ink(text.Color), s.Theme, s.Section, s.Mode, s.Contrast, s.Builder, s.Motion);
        // A LINKED RUN is a navigation surface of its own: the layout knows which pixels the words
        // cover, and nothing else does on a target that draws its own glyphs. The POINTER registers
        // one region per piece, so a link that wraps is pressable on both its lines; the KEYBOARD
        // gets one stop for the link, under the id RichTextRuns gives it (#255), in the paragraph's
        // position.
        foreach (var link in RichTextRuns.LinksOf(s.Node, align))
        {
            foreach (var rect in link.Rects)
                s.Input.Add(new LinkRegion(rect, link.Destination, link.Id, PositionOf(s.Node)));
            s.Input.Add(new FocusStop(link.Id, PositionOf(s.Node), null, null, link.Bounds));

            // Focused by its id alone: a run is not a node, so nothing up the dispatch could have
            // recognised it and set the pending ring.
            if (s.Press.FocusedId == link.Id) FocusRing(s, link.Bounds, default);
        }
    }

    // Spec B9 fence: the entry renders the W4 one-line placeholder bar — value in
    // TextPrimary, empty shows the placeholder in the theme's Placeholder, the section's both. Caret/selection/IME land at M4.
    private void EmitTextEntry(TextEntry entry, EmitState s)
    {
        EmitEntry(s.Node, entry, s.Content, s.Ink(null), s.Theme, s.Section, s.Mode, s.Contrast, s.Builder, s.Input, s.Press, s.Motion);
    }

    private void EmitCode(CodeSurface surface, EmitState s)
    {
        EmitCodeSurface(s.Node, surface, UnderSurface(s, surface.Model.FocusNode, surface.OnChanged));
    }

    /// <summary>The code surface's carets, painted once its child has been — see
    /// <see cref="EmitCarets"/>.</summary>
    private void EmitCodeCaret(CodeSurface surface, EmitState s)
    {
        EmitCarets(s.Node, surface.Model.Carets, surface.CaretColor, s.Section, s.Mode, s.Contrast, s.Builder, s.Press);
    }

    /// <summary>2dp: thin enough to sit between glyphs, thick enough to see on a scaled display.</summary>
    private const float CaretWidth = 2f;

    /// <summary>How close to the right edge the caret may ride before the text slides: enough to
    /// see the caret itself plus a sliver of what comes next.</summary>
    private const float CaretFollowMargin = 8f;

    /// <summary>
    /// Device pixels per dp a text is drawn at: the device scale times every scale the transforms around it add (#2342).
    /// A text's raster is sampled <c>Nearest</c>, which is right while a texel maps to one device pixel, so it is made at
    /// this scale and drawn at its size in dp, as Skia rasterizes a glyph at the scale it is drawn at and as the browser
    /// does. With no scale around it, the common case, this is the device scale and the raster is the one it always was.
    /// A scale is snapped to a 32nd, so a text whose scale animates is rasterized once per step rather than once per
    /// frame, and it stops growing at four times the device scale: past that a zoom magnifies the raster it has, rather
    /// than asking the platform for a texture that grows with it.
    /// </summary>
    private static float DrawnScale(DisplayListBuilder builder, MotionScope motion)
    {
        var drawn = builder.CurrentTransform.AverageScale();
        if (!float.IsFinite(drawn) || drawn <= 0) return motion.RenderScale;
        var snapped = MathF.Round(drawn * 32f) / 32f;
        if (MathF.Abs(snapped - motion.RenderScale) < 1f / 64f || snapped <= 0) return motion.RenderScale;
        return MathF.Min(snapped, 4f * motion.RenderScale);
    }

    /// <summary>
    /// W4: REAL text when the platform service is present — one A8 raster per block (cached by
    /// content/style/width/scale/alignment; the tint carries the color, so one raster serves both
    /// modes), drawn as a single Texture command over the node bounds.
    /// <para>
    /// With NO service, the deterministic placeholder bars (tests, headless): one soft bar per
    /// measured line, 55% of the line box in the text color at 30% alpha, until the
    /// HarfBuzz/FreeType stack lands. A rich paragraph is a bar for each stretch of one color, so a
    /// golden says where its runs are and in what. Unmistakably a placeholder, and it verifies layout geometry
    /// in goldens — regenerating those when real glyphs arrive is by design.
    /// </para>
    /// <para>
    /// Two summaries used to sit here, one per half, which is not valid on one member: the second
    /// silently won and the placeholder half went undocumented wherever docs are read from the
    /// assembly.
    /// </para>
    /// </summary>
    private static void EmitText(LayoutNode node, Text text, ContentStyle? around, ColorToken ink, IAppTheme theme, IAppTheme faces, ThemeMode mode, ContrastLevel contrast, DisplayListBuilder builder, MotionScope motion)
    {
        var look = text.Under(around);
        // A RICH paragraph is drawn PIECE BY PIECE — one raster per run per line, each in its own
        // style. Drawn as one raster of the joined text, a sentence lost its bold, its inline code
        // and its links at once, and the native side of every markdown page was flat prose.
        // Rasterized at the scale it is drawn at, so a texel stays one device pixel under a scale around it (#2342).
        var drawn = DrawnScale(builder, motion);
        if (motion.TextRasterizer is { } runRasterizer && node.TextRuns is { Count: > 0 } fragments)
        {
            var cache = motion.TextCache ?? TextRasterCache.Shared;
            var baseColor = ink.Resolve(mode, contrast);
            // Alignment cannot ride the raster here — each fragment is its own one-word raster and
            // the LINE is what gets aligned, so the offset goes on the piece's x. The layout knows
            // which line a piece landed on and the measurement knows that line's width.
            foreach (var fragment in fragments)
            {
                if (fragment.Content == " ") continue;   // a space paints nothing
                // Start: a piece is one word rasterized ALONE, and the LINE it sits on is what
                // gets aligned — below, on the piece's x.
                var raster = cache.Get(runRasterizer, fragment.Content, fragment.Style, motion.TypeScale,
                    float.PositiveInfinity, 1, drawn, TextAlignment.Start);
                if (raster is null) continue;
                var rect = new Rect(
                    node.Bounds.X + fragment.X + RichTextRuns.Shift(node, look.Align, fragment),
                    node.Bounds.Y + fragment.Y - raster.PadTop / drawn,
                    raster.Texture.Width / drawn,
                    raster.Texture.Height / drawn);
                var runInk = fragment.Color is { } runColor ? runColor.Resolve(mode, contrast) : baseColor;
                builder.Glyphs(rect, runInk, raster.Texture);
            }
            return;
        }

        if (motion.TextRasterizer is { } rasterizer && node.Text is { } measured)
        {
            // At the window layout measured it against, so the raster is the box layout made.
            var style = text.Resolve(theme, faces, around).AtWindow(motion.ViewportW, motion.TypeScale);
        if (text.Italic) style = style with { Italic = true };
            var raster = (motion.TextCache ?? TextRasterCache.Shared).Get(
                rasterizer, text.PlainContent, style, motion.TypeScale, node.Bounds.Width, look.MaxLines,
                drawn, look.Align);
            if (raster is not null)
            {
                // The bitmap may carry ink ABOVE the line box (a tall ascender, an accent); it
                // was grown upward, so the draw rises by the same amount and the line box itself
                // still sits exactly where layout put it.
                var rect = new Rect(node.Bounds.X, node.Bounds.Y - raster.PadTop / drawn,
                    raster.Texture.Width / drawn, raster.Texture.Height / drawn);
                if (text.Gradient is { } g)
                {
                    // Gradient text: the glyph coverage is tinted by the gradient's paint, laid over the text's own
                    // box, as `background-clip: text` lays it on the web: the gradient box is the element. A line that
                    // draws its own tracking has a bitmap wider than its text, and the box is the text's.
                    var box = rect with { Width = raster.TextWidth / drawn };
                    builder.Glyphs(rect, g.Accept(GradientPaint.Shared, new GradientPlacing(box, mode, contrast)),
                        raster.Texture);
                    return;
                }

                var color = ink.Resolve(mode, contrast);
                builder.Glyphs(rect, color, raster.Texture);
                return;
            }
        }
        EmitTextPlaceholder(node, look.Align, ink, mode, contrast, builder);
    }

    private static void EmitTextPlaceholder(LayoutNode node, TextAlignment align, ColorToken ink, ThemeMode mode, ContrastLevel contrast, DisplayListBuilder builder)
    {
        if (node.Text is not { } measurement) return;
        var color = ink.Resolve(mode, contrast).WithOpacity(0.30f);
        var barHeight = measurement.LineHeight * 0.55f;

        if (node.TextRuns is { Count: > 0 } fragments)
        {
            for (var i = 0; i < fragments.Count;)
            {
                var last = i;
                while (last + 1 < fragments.Count && fragments[last + 1].Line == fragments[i].Line
                    && fragments[last + 1].Color == fragments[i].Color) last++;
                var from = RichTextRuns.RectOf(node, align, fragments[i]);
                var width = MathF.Min(RichTextRuns.RectOf(node, align, fragments[last]).Right, node.Bounds.Right) - from.X;
                if (width > 0)
                    builder.FillRRect(
                        new RRect(new Rect(from.X, from.Y + (measurement.LineHeight - barHeight) / 2, width, barHeight),
                            new CornerRadii(barHeight / 3)),
                        Paint.Solid(fragments[i].Color is { } own ? own.Resolve(mode, contrast).WithOpacity(0.30f) : color));
                i = last + 1;
            }
            return;
        }

        for (var i = 0; i < measurement.Lines.Count; i++)
        {
            var line = measurement.Lines[i];
            if (line.Width <= 0) continue;
            var y = node.Bounds.Y + i * measurement.LineHeight + (measurement.LineHeight - barHeight) / 2;
            // The bars align too. They stand in for the glyphs on a frame with no platform text
            // service, which is every golden test — so this is where alignment is ASSERTABLE
            // without a Mac, an emulator or a Windows box in the loop.
            var barWidth = MathF.Min(line.Width, node.Bounds.Width);
            builder.FillRRect(
                new RRect(new Rect(node.Bounds.X + align.Offset(node.Bounds.Width, barWidth), y,
                        barWidth, barHeight),
                    new CornerRadii(barHeight / 3)),
                Paint.Solid(color));
        }
    }

    /// <summary>The TextEntry stand-in (spec B9 fence): one soft bar per the W4 text placeholder
    /// convention — the VALUE in the entry's text color, an empty value shows the PLACEHOLDER in
    /// TextMuted. Deterministic layout geometry until the real text stack (M4).</summary>
    /// <summary>
    /// An editable field: its text, its caret, and the region that makes it clickable.
    /// <para>
    /// The bar this used to draw was the W4 fence, kept long after the fence came down — every other
    /// string on screen was already rastering real glyphs. A field that shows a grey bar instead of
    /// what you typed is not a placeholder for a missing feature; it is a field nobody can use.
    /// </para>
    /// </summary>
    private static void EmitEntry(LayoutNode node, TextEntry entry, ContentStyle? around, ColorToken ink, IAppTheme theme, IAppTheme section,
        ThemeMode mode, ContrastLevel contrast,
        DisplayListBuilder builder, InputSink input, PressScope press, MotionScope motion)
    {
        // Clickable even when empty and even without a rasterizer: the region is where the caret
        // comes from, and an empty field is exactly the one you most need to click into.
        if (entry.Disabled) input.AddDisabled();
        else input.Add(new TextRegion(node.Bounds, entry, PositionOf(node), Around: around));

        var editing = press.TextAt is not null && ReferenceEquals(node.Element, press.TextAt);
        // What the field holds is what its position keeps: what was typed, until the page builds it
        // again (#996). The measure broke these same lines from the same text.
        var text = FieldText.Of(node.Element, entry);
        // The composition in flight renders INSIDE the value at the caret — underlined below, caret
        // at its end — while the VALUE stays untouched until the platform commits. An obscured
        // field composes blind: echoing the composition would echo the secret.
        var marked = editing && !entry.Obscure ? press.MarkedText : "";
        var caretInValue = Math.Min(press.CaretIndex, text.Length);
        var composed = marked.Length > 0 ? text.Insert(caretInValue, marked) : text;
        var value = entry.Obscure ? new string('•', composed.Length) : composed;
        var effectiveCaret = Math.Min(caretInValue + marked.Length, value.Length);
        // A field that draws its own placeholder shows none here, and still says it (#3010).
        var shown = value.Length > 0 ? value : entry.DrawsPlaceholder ? entry.Placeholder ?? "" : "";
        var token = value.Length > 0 ? ink : section.Placeholder;
        // The colour the box hands down for the caret and the composition's underline, else the text's (#3010).
        var caret = around?.Caret ?? ink;
        var style = entry.Resolve(theme, section, around).AtWindow(motion.ViewportW, motion.TypeScale);

        var advance = 0f;
        var shift = 0f;
        var caretHeight = node.Text?.LineHeight ?? style.LineHeight;
        if (motion.TextRasterizer is null)
        {
            // No platform text service — headless tests, and any surface where glyphs are not
            // available yet. The soft bar is the same stand-in `Text` falls back to; the caret still
            // draws, because where it is remains the useful thing to see.
            if (value.Length > 0 || entry.DrawsPlaceholder) EmitEntryPlaceholder(node, text, ink, section, mode, contrast, builder);
        }
        else if (shown.Length > 0)
        {
            var rasterizer = motion.TextRasterizer;
            // While EDITING, the raster is unbounded and the FIELD is the window onto it — the
            // browser's own input behaviour. Bounded-and-ellipsized is for reading, and an ellipsis
            // in a field someone is typing into hides exactly the characters they just typed.
            // Start: a field is not a paragraph, and the caret arithmetic below reads the raster's
            // width, less the ink past the text, as the text's — an aligned one is padded and would lie about it.
            var raster = (motion.TextCache ?? TextRasterCache.Shared)
                .Get(rasterizer, shown, style, motion.TypeScale,
                    editing ? float.MaxValue : node.Bounds.Width, 1, motion.RenderScale, TextAlignment.Start);
            if (raster is not null)
            {
                var width = raster.TextWidth / motion.RenderScale;
                // Where the caret goes is a measurement of the text BEFORE it, not a fraction of the
                // whole: proportional glyphs make "iii" and "WWW" different widths at equal length.
                advance = effectiveCaret >= value.Length
                    ? (value.Length > 0 ? width : 0)
                    : MeasureUpTo(rasterizer, value, effectiveCaret, style, motion);

                // The window FOLLOWS the caret: when it would leave the right edge, the text slides
                // left just enough to keep it visible (a small margin shows the character being
                // approached). Derived from the caret alone — no scroll state to desynchronize.
                if (editing && advance > node.Bounds.Width - CaretFollowMargin)
                    shift = advance - (node.Bounds.Width - CaretFollowMargin);

                // MEASURED at the device's scale and DRAWN at the scale around the field (#2430): the caret stands where it
                // stands with no scale, whichever raster its measure comes from, and the glyphs are as sharp as a Text's.
                // A line being edited has no width to wrap at, so past the longest raster the measured one is magnified.
                var drawn = DrawnScale(builder, motion);
                var glyphs = raster;
                if (drawn != motion.RenderScale && (drawn < motion.RenderScale || width * drawn <= CurveRaster.LongestSide)
                    && (motion.TextCache ?? TextRasterCache.Shared).Get(rasterizer, shown, style, motion.TypeScale,
                        editing ? float.MaxValue : node.Bounds.Width, 1, drawn, TextAlignment.Start) is { } sharp)
                    glyphs = sharp;
                else
                    drawn = motion.RenderScale;
                // Risen by the ink above the line box, as a Text's raster is, so the words stand on the line the caret stands on.
                var rect = new Rect(node.Bounds.X - shift, node.Bounds.Y - glyphs.PadTop / drawn,
                    glyphs.Texture.Width / drawn, glyphs.Texture.Height / drawn);
                var glyphInk = token.Resolve(mode, contrast);
                // The selection's band stands UNDER the glyphs, as a browser paints it: a theme may answer an opaque
                // one, which would cover the text it marks.
                var (selectedFrom, selectedTo) = editing && !entry.Disabled && press.SelectionEnd > press.SelectionStart
                    ? Stretch(rasterizer, press.SelectionStart, press.SelectionEnd)
                    : (0f, 0f);
                if (selectedTo > selectedFrom)
                    builder.FillRRect(
                        new RRect(new Rect(node.Bounds.X + selectedFrom, node.Bounds.Y, selectedTo - selectedFrom, caretHeight),
                            new CornerRadii(1)),
                        Paint.Solid(section.Selection.Resolve(mode, contrast)));
                if (selectedTo > selectedFrom && section.OnSelection is { } onSelection)
                {
                    // The same glyphs in three windows, so the selected ones are drawn once, in their own colour.
                    GlyphsWithin(0, selectedFrom, glyphInk);
                    GlyphsWithin(selectedFrom, selectedTo, onSelection.Resolve(mode, contrast));
                    GlyphsWithin(selectedTo, node.Bounds.Width, glyphInk);
                }
                else if (shift > 0 || width > node.Bounds.Width)
                {
                    GlyphsWithin(0, node.Bounds.Width, glyphInk);
                }
                else
                {
                    builder.Glyphs(rect, glyphInk, glyphs.Texture);
                }

                // A window along the line, not across it: the ink above and below the line box stays.
                void GlyphsWithin(float from, float to, Color color)
                {
                    if (to <= from) return;
                    builder.PushClip(new RRect(new Rect(node.Bounds.X + from, rect.Y, to - from, rect.Height), default));
                    builder.Glyphs(rect, color, glyphs.Texture);
                    builder.PopClip();
                }
            }
        }

        if (!editing || entry.Disabled) return;

        // The composition's underline — the one visual that says "this text is not yours yet". The
        // desktop's sits at the caret outside the value; a phone keyboard's is a range of the value.
        var (underlineFrom, underlineTo) = marked.Length > 0
            ? (caretInValue, caretInValue + marked.Length)
            : !entry.Obscure && press.Composing is { } composing && composing.Text == text
                ? (composing.Start, composing.End)
                : (0, 0);
        if (underlineTo > underlineFrom && motion.TextRasterizer is { } markedRasterizer)
        {
            var (from, to) = Stretch(markedRasterizer, underlineFrom, underlineTo);
            if (to > from)
                builder.FillRRect(
                    new RRect(new Rect(node.Bounds.X + from, node.Bounds.Y + caretHeight - 2f, to - from, 1.5f),
                        new CornerRadii(0.75f)),
                    Paint.Solid(caret.Resolve(mode, contrast)));
        }

        // The caret is drawn WITH the selection, not instead of it. The band says which characters
        // are held; the caret says which END you are holding — the one ⇧→ will move, the one the
        // next character replaces from. Hiding it is why a selection used to feel directionless.
        if (!press.CaretVisible) return;
        builder.FillRRect(
            new RRect(new Rect(node.Bounds.X + advance - shift, node.Bounds.Y, CaretWidth, caretHeight),
                new CornerRadii(0)),
            Paint.Solid(caret.Resolve(mode, contrast)));

        // Where the characters from `start` to `end` stand in the field, as far as it shows them.
        (float From, float To) Stretch(Framework.ITextRasterizer rasterizer, int start, int end) =>
            (MathF.Max(MeasureUpTo(rasterizer, value, start, style, motion) - shift, 0),
                MathF.Min(MeasureUpTo(rasterizer, value, end, style, motion) - shift, node.Bounds.Width));
    }

    private static void EmitEntryPlaceholder(LayoutNode node, string text, ColorToken ink, IAppTheme section, ThemeMode mode,
        ContrastLevel contrast, DisplayListBuilder builder)
    {
        if (node.Text is not { } measurement || measurement.Lines.Count == 0) return;
        var hasValue = text.Length > 0;
        var token = hasValue ? ink : section.Placeholder;
        var color = token.Resolve(mode, contrast).WithOpacity(0.30f);
        var line = measurement.Lines[0];
        if (line.Width <= 0) return;

        var barHeight = measurement.LineHeight * 0.55f;
        var y = node.Bounds.Y + (measurement.LineHeight - barHeight) / 2;
        builder.FillRRect(
            new RRect(new Rect(node.Bounds.X, y, MathF.Min(line.Width, node.Bounds.Width), barHeight),
                new CornerRadii(barHeight / 3)),
            Paint.Solid(color));
    }

    /// <summary>
    /// An editable code surface takes the pointer and the keyboard: its region registers BEFORE its
    /// child is emitted, under whatever the child draws on top of it — a button inside the code is
    /// still a button. Nothing is painted here; the child draws the code and every mark under it.
    /// </summary>
    private static void EmitCodeSurface(LayoutNode node, CodeSurface surface, InputSink input)
    {
        var (offered, notes) = OffersOf(node, surface.Options is not null);
        input.Add(new CodeRegion(node.Bounds, surface, PositionOf(node), offered, Notes: notes));
    }

    /// <summary>Where a surface's offers landed: its options, its second child when it has some
    /// (<paramref name="offering"/>), laid where they stand (MeasureVisitor), and its notes, the children after them.
    /// A code surface's and a sheet's alike (#989).</summary>
    private static (Rect? Offered, List<Rect>? Notes) OffersOf(LayoutNode node, bool offering)
    {
        Rect? offered = offering && node.Children.Count > 1 ? node.Children[1].Bounds : null;
        List<Rect>? notes = null;
        for (var i = offering ? 2 : 1; i < node.Children.Count; i++)
            (notes ??= []).Add(node.Children[i].Bounds);
        return (offered, notes);
    }

    /// <summary>
    /// The carets over an editable code surface, painted AFTER its child — on top of the text and of
    /// every layer the child raised.
    /// <para>
    /// They used to be painted BEFORE the child, on the reasoning that the code should paint over
    /// them, and the child's own backgrounds did exactly that: the active line's wash is opaque, so
    /// the caret — which is always on the active line — was covered by the stripe that marks where
    /// it is. The selection is the child's to draw now, in its own mark layer under the text; the
    /// caret is all that is left here, because it is the one mark that blinks.
    /// </para>
    /// <para>
    /// Painted, never computed: the MODEL answers where every caret goes, in the surface's own
    /// coordinates, and this only offsets them by where the surface landed.
    /// </para>
    /// </summary>
    private static void EmitCarets(LayoutNode node, IReadOnlyList<Rect> carets, ColorToken? caretColor,
        IAppTheme section, ThemeMode mode, ContrastLevel contrast, DisplayListBuilder builder, PressScope press)
    {
        var editing = press.TextAt is not null && ReferenceEquals(node.Element, press.TextAt);
        if (!editing || !press.CaretVisible || carets.Count == 0) return;

        var ink = Paint.Solid((caretColor ?? section.TextPrimary).Resolve(mode, contrast));
        for (var i = 0; i < carets.Count; i++)
        {
            var caret = carets[i];
            builder.FillRRect(new RRect(new Rect(node.Bounds.X + caret.X, node.Bounds.Y + caret.Y,
                caret.Width, caret.Height), new CornerRadii(0)), ink);
        }
    }

    /// <summary>The width of the first <paramref name="count"/> characters — the caret's x.</summary>
    private static float MeasureUpTo(Framework.ITextRasterizer rasterizer, string value, int count,
        TypeStyle style, MotionScope motion)
    {
        if (count <= 0) return 0;
        var raster = (motion.TextCache ?? TextRasterCache.Shared).Get(
            rasterizer, value[..Math.Min(count, value.Length)], style, motion.TypeScale, float.MaxValue, 1,
            motion.RenderScale, TextAlignment.Start);   // a PREFIX's width: padding it would move the caret
        return raster is null ? 0 : raster.TextWidth / motion.RenderScale;
    }
}
