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

    /// <summary>How close to the right edge the caret may ride before the text slides: enough to
    /// see the caret itself plus a sliver of what comes next.</summary>
    internal const float CaretFollowMargin = 8f;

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
    /// modes), drawn as a single Texture command over the node bounds, and one more for each page of
    /// glyphs with colours of their own (<see cref="EmitGlyphs"/>).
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
                EmitGlyphs(builder, rect, Paint.Solid(runInk), raster, drawn);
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
                    EmitGlyphs(builder, rect, g.Accept(GradientPaint.Shared, new GradientPlacing(box, mode, contrast)),
                        raster, drawn);
                    return;
                }

                var color = ink.Resolve(mode, contrast);
                EmitGlyphs(builder, rect, Paint.Solid(color), raster, drawn);
                return;
            }
        }
        EmitTextPlaceholder(node, look.Align, ink, mode, contrast, builder);
    }

    /// <summary>
    /// One raster of text at <paramref name="rect"/>: its coverage in <paramref name="ink"/>, then each page of its color
    /// glyphs over it (#1073), at the ink's opacity and in no colour of its. A gradient is painted through every glyph, an
    /// emoji's outline too, as `background-clip: text` paints it on the web.
    /// </summary>
    internal static void EmitGlyphs(DisplayListBuilder builder, in Rect rect, in Paint ink, TextRasterCache.Entry raster, float drawn)
    {
        builder.Glyphs(rect, ink, raster.Texture);
        if (raster.Colors is not { } colors) return;
        for (var i = 0; i < colors.Count; i++)
        {
            var color = colors[i];
            builder.Glyphs(new Rect(rect.X + color.X / drawn, rect.Y + color.Y / drawn,
                    color.Texture.Width / drawn, color.Texture.Height / drawn),
                ink, ink.Kind == PaintKind.Solid ? color.Texture : color.Outline);
        }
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
        // The colour the box hands down for the caret and the composition's underline, else the text's (#3010).
        var caret = around?.Caret ?? ink;
        var style = entry.Resolve(theme, section, around).AtWindow(motion.ViewportW, motion.TypeScale);
        var lineHeight = node.Text?.LineHeight ?? style.LineHeight;
        var paint = new EntryPaint(node.Bounds, lineHeight, style, section, mode, contrast, builder, motion);
        var glyphInk = (value.Length > 0 ? ink : section.Placeholder).Resolve(mode, contrast);
        // No platform text service (headless tests, and any surface where glyphs are not available yet) draws the soft
        // bar `Text` falls back to. The caret still draws, because where it is remains the useful thing to see.
        var bars = motion.TextRasterizer is null;
        if (bars) glyphInk = glyphInk.WithOpacity(0.30f);
        var (selectedFrom, selectedTo) = editing && !entry.Disabled && press.SelectionEnd > press.SelectionStart
            ? (press.SelectionStart, press.SelectionEnd)
            : (0, 0);
        // The desktop's composition sits at the caret outside the value; a phone keyboard's is a range of the value.
        var (underlineFrom, underlineTo) = !editing || entry.Disabled ? (0, 0)
            : marked.Length > 0 ? (caretInValue, caretInValue + marked.Length)
            : !entry.Obscure && press.Composing is { } composing && composing.Text == text ? (composing.Start, composing.End)
            : (0, 0);
        var drawn = DrawnScale(builder, motion);
        var shift = 0f;

        if (FieldLines.Takes(entry))
        {
            EmitEntryLines(value.Length > 0 ? null : shown);
            return;
        }

        var advance = 0f;
        if (bars)
        {
            if (shown.Length > 0 && node.Text is { Lines: { Count: > 0 } measured }) paint.Bar(measured[0].Width, 0, glyphInk);
        }
        else if (paint.Raster(shown, editing ? float.MaxValue : node.Bounds.Width, motion.RenderScale) is { } raster)
        {
            // While EDITING, the raster is unbounded and the FIELD is the window onto it — the
            // browser's own input behaviour. Bounded-and-ellipsized is for reading, and an ellipsis
            // in a field someone is typing into hides exactly the characters they just typed.
            advance = effectiveCaret < value.Length ? paint.Across(value, effectiveCaret)
                : value.Length > 0 ? raster.TextWidth / motion.RenderScale : 0;

            // The window follows the caret by the least that shows it, a small margin of what comes next at the right,
            // and stands where it was while the caret moves inside it. It was derived from the caret alone, which pinned
            // a caret past the edge there: one step back slid the text, and an end dragged there ran from the finger.
            if (editing)
            {
                var room = node.Bounds.Width - CaretFollowMargin;
                var line = value.Length > 0 ? raster.TextWidth / motion.RenderScale : 0;
                shift = Math.Clamp(FieldText.SlidOf(node.Element), 0, MathF.Max(0, line - room));
                shift = MathF.Min(MathF.Max(shift, advance - room), advance);
            }

            var (from, to) = selectedTo > selectedFrom ? Stretch(value, selectedFrom, selectedTo) : (0f, 0f);
            paint.Line(shown, 0, shift, editing ? float.MaxValue : node.Bounds.Width, glyphInk, from, to, drawn);
        }

        FieldText.Slide(node.Element, shift);
        if (!editing || entry.Disabled) return;
        if (underlineTo > underlineFrom && !bars)
        {
            var (from, to) = Stretch(value, underlineFrom, underlineTo);
            paint.Underline(from, to, 0, caret);
        }

        // The caret is drawn WITH the selection, not instead of it. The band says which characters
        // are held; the caret says which END you are holding — the one ⇧→ will move, the one the
        // next character replaces from. Hiding it is why a selection used to feel directionless.
        if (press.CaretVisible) paint.Caret(advance - shift, 0, caret);

        // Where the characters of a line from `start` to `end` stand in the field, as far as it shows them.
        (float From, float To) Stretch(string line, int start, int end) =>
            (MathF.Max(paint.Across(line, start) - shift, 0),
                MathF.Min(paint.Across(line, end) - shift, node.Bounds.Width));

        // A field of several lines: the text wrapped to its width, scrolled inside its height. `placeholder` is what it
        // draws instead while it holds nothing, under a caret that stands in the empty value.
        void EmitEntryLines(string? placeholder)
        {
            var at = PositionOf(node);
            var room = node.Bounds;
            var lines = FieldLines.Draw(at, value, style, motion.TypeScale, room.Width, motion.TextMeasurer);
            var range = MathF.Max(0, lines.Height - room.Height);
            var offset = Math.Clamp(ScrollClock.OffsetOf(at) ?? 0, 0, range);
            var caretLine = lines.LineAt(effectiveCaret, press.CaretUpstream);
            if (editing && press.CaretMoved)
            {
                // The least that brings the caret's line whole into the field, which is all a browser scrolls by.
                var top = caretLine * lineHeight;
                offset = MathF.Min(MathF.Max(offset, top + lineHeight - room.Height), MathF.Min(top, range));
                ScrollClock.Follow(at, offset, range);
            }
            else
            {
                ScrollClock.Settle(at, offset, range);
            }
            if (range > 0) input.Add(new ScrollRegion(room, at, range, ScrollAxis.Vertical) { Drawn = offset });

            var words = placeholder is null ? lines
                : FieldLines.Draw(null, placeholder, style, motion.TypeScale, room.Width, motion.TextMeasurer);
            // Cut where there is more to show, and the ink over the first line and under the last one stays.
            var overflows = words.Height > room.Height;
            if (overflows)
            {
                var over = offset > 0 ? 0 : lineHeight;
                var under = offset < words.Height - room.Height ? 0 : lineHeight;
                builder.PushClip(new RRect(new Rect(room.X - lineHeight, room.Y - over, room.Width + 2 * lineHeight,
                    room.Height + over + under), default));
            }

            var last = Math.Min(words.Count - 1, (int)MathF.Ceiling((offset + room.Height) / lineHeight) - 1);
            for (var i = (int)(offset / lineHeight); i <= last; i++)
            {
                var line = words[i];
                var text = words.TextOf(i);
                var top = i * lineHeight - offset;
                var (from, to) = OnLine(selectedFrom, selectedTo);
                // A break that is selected shows past the end of its line, or an empty line would show nothing.
                if (selectedFrom <= line.End && selectedTo > line.End && !words.Wraps(i))
                    to = MathF.Min(MathF.Max(from, to) + lineHeight / 4, room.Width);
                paint.Line(text, top, 0, float.MaxValue, glyphInk, from, to, drawn);
                if (bars) paint.Bar(line.Width, top, glyphInk);
                (from, to) = OnLine(underlineFrom, underlineTo);
                paint.Underline(from, to, top, caret);

                // Where what is on this line of the stretch from `start` to `end` stands across the field.
                (float From, float To) OnLine(int start, int end) =>
                    end <= start || start > line.End || end <= line.Start ? (0, 0)
                    : Stretch(text, Math.Max(start, line.Start) - line.Start, Math.Min(end, line.End) - line.Start);
            }

            if (editing && !entry.Disabled && press.CaretVisible)
                paint.Caret(MathF.Max(0, MathF.Min(room.Width - EntryPaint.CaretWidth,
                    paint.Across(lines.TextOf(caretLine), effectiveCaret - lines[caretLine].Start))),
                    caretLine * lineHeight - offset, caret);
            if (overflows) builder.PopClip();
        }
    }

    /// <summary>
    /// An editable code surface takes the pointer and the keyboard: its region registers BEFORE its
    /// child is emitted, under whatever the child draws on top of it — a button inside the code is
    /// still a button. Nothing is painted here; the child draws the code and every mark under it.
    /// </summary>
    private static void EmitCodeSurface(LayoutNode node, CodeSurface surface, InputSink input) =>
        input.Add(new CodeRegion(node.Bounds, surface, PositionOf(node)));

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
}
