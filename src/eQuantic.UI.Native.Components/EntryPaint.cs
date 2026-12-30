using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a text entry's lines are painted with: the box they stand in, the type they are set in and the frame that draws
/// them. An entry of one line paints one, moved to keep its caret in view, and one of several paints each line it shows, so
/// the glyphs, the selection and the caret of both are drawn by the same hand.
/// </summary>
internal readonly struct EntryPaint(Rect bounds, float lineHeight, TypeStyle style, IAppTheme section, ThemeMode mode,
    ContrastLevel contrast, DisplayListBuilder builder, MotionScope motion)
{
    /// <summary>2dp: thin enough to sit between glyphs, thick enough to see on a scaled display.</summary>
    public const float CaretWidth = 2f;

    private TextRasterCache Cache => motion.TextCache ?? TextRasterCache.Shared;

    /// <summary>The raster of <paramref name="text"/> on one line at <paramref name="scale"/> device pixels per dp, or null
    /// with no text service or nothing to draw. Start: a field is not a paragraph, and the caret reads the raster's width,
    /// less the ink past the text, as the text's: an aligned one is padded and would lie about it.</summary>
    public TextRasterCache.Entry? Raster(string text, float room, float scale) =>
        motion.TextRasterizer is { } rasterizer && text.Length > 0
            ? Cache.Get(rasterizer, text, style, motion.TypeScale, room, 1, scale, TextAlignment.Start)
            : null;

    /// <summary>How far from the start of <paramref name="text"/>, one line of it, the place after its first
    /// <paramref name="count"/> characters is. A measurement of the text BEFORE it, not a fraction of the whole:
    /// proportional glyphs make "iii" and "WWW" different widths at equal length.</summary>
    public float Across(string text, int count)
    {
        if (count <= 0) return 0;
        var before = text[..Math.Min(count, text.Length)];
        if (motion.TextRasterizer is null)
            return motion.TextMeasurer.Measure(before, style, motion.TypeScale, float.PositiveInfinity, 1).Lines[0].Width;
        return Raster(before, float.PositiveInfinity, motion.RenderScale) is { } raster ? raster.TextWidth / motion.RenderScale : 0;
    }

    /// <summary>
    /// One line of the field: <paramref name="text"/> in <paramref name="ink"/>, <paramref name="top"/> below the field's
    /// own top and moved left by <paramref name="shift"/>, over the band of what is selected on it, from
    /// <paramref name="from"/> to <paramref name="to"/> across the field.
    /// </summary>
    /// <param name="text">The line's text, or as much of it as <paramref name="room"/> holds, ending in the mark.</param>
    /// <param name="top">Where the line starts, from the field's top.</param>
    /// <param name="shift">How far the line slid left.</param>
    /// <param name="room">The width the text is cut to.</param>
    /// <param name="ink">The colour of the glyphs that are not selected.</param>
    /// <param name="from">Where the selected stretch starts across the field.</param>
    /// <param name="to">Where it ends, no further than it starts for none.</param>
    /// <param name="drawn">Device pixels per dp the field is drawn at, a scale around it included.</param>
    public void Line(string text, float top, float shift, float room, Color ink, float from, float to, float drawn)
    {
        // The selection's band stands UNDER the glyphs, as a browser paints it: a theme may answer an opaque
        // one, which would cover the text it marks.
        if (to > from)
            builder.FillRRect(
                new RRect(new Rect(bounds.X + from, bounds.Y + top, to - from, lineHeight), new CornerRadii(1)),
                Paint.Solid(section.Selection.Resolve(mode, contrast)));
        if (Raster(text, room, motion.RenderScale) is not { } glyphs) return;

        // MEASURED at the device's scale and DRAWN at the scale around the field (#2430): the caret stands where it
        // stands with no scale, whichever raster its measure comes from, and the glyphs are as sharp as a Text's.
        // A line being edited has no width to wrap at, so past the longest raster the measured one is magnified.
        var width = glyphs.TextWidth / motion.RenderScale;
        if (drawn != motion.RenderScale && (drawn < motion.RenderScale || width * drawn <= CurveRaster.LongestSide)
            && Raster(text, room, drawn) is { } sharp)
            glyphs = sharp;
        else
            drawn = motion.RenderScale;
        // Risen by the ink above the line box, as a Text's raster is, so the words stand on the line the caret stands on.
        var rect = new Rect(bounds.X - shift, bounds.Y + top - glyphs.PadTop / drawn,
            glyphs.Texture.Width / drawn, glyphs.Texture.Height / drawn);
        if (to > from && section.OnSelection is { } onSelection)
        {
            // The same glyphs in three windows, so the selected ones are drawn once, in their own colour.
            Within(rect, glyphs, drawn, 0, from, ink);
            Within(rect, glyphs, drawn, from, to, onSelection.Resolve(mode, contrast));
            Within(rect, glyphs, drawn, to, bounds.Width, ink);
        }
        else if (shift > 0 || width > bounds.Width)
        {
            Within(rect, glyphs, drawn, 0, bounds.Width, ink);
        }
        else
        {
            EmitVisitor.EmitGlyphs(builder, rect, Paint.Solid(ink), glyphs, drawn);
        }
    }

    /// <summary>The line's glyphs in the window from <paramref name="from"/> to <paramref name="to"/> across the field: a
    /// window along the line, not across it, so the ink above and below the line box stays.</summary>
    private void Within(in Rect rect, TextRasterCache.Entry glyphs, float drawn, float from, float to, Color ink)
    {
        if (to <= from) return;
        builder.PushClip(new RRect(new Rect(bounds.X + from, rect.Y, to - from, rect.Height), default));
        EmitVisitor.EmitGlyphs(builder, rect, Paint.Solid(ink), glyphs, drawn);
        builder.PopClip();
    }

    /// <summary>The soft bar that stands for a line <paramref name="width"/> wide where there is no text service.</summary>
    public void Bar(float width, float top, Color ink)
    {
        if (width <= 0) return;
        var height = lineHeight * 0.55f;
        builder.FillRRect(
            new RRect(new Rect(bounds.X, bounds.Y + top + (lineHeight - height) / 2, MathF.Min(width, bounds.Width), height),
                new CornerRadii(height / 3)),
            Paint.Solid(ink));
    }

    /// <summary>The composition's underline on a line, the one visual that says "this text is not yours yet".</summary>
    public void Underline(float from, float to, float top, ColorToken ink)
    {
        if (to > from)
            builder.FillRRect(
                new RRect(new Rect(bounds.X + from, bounds.Y + top + lineHeight - 2f, to - from, 1.5f), new CornerRadii(0.75f)),
                Paint.Solid(ink.Resolve(mode, contrast)));
    }

    /// <summary>The caret, <paramref name="across"/> from the field's start on the line at <paramref name="top"/>.</summary>
    public void Caret(float across, float top, ColorToken ink) =>
        builder.FillRRect(
            new RRect(new Rect(bounds.X + across, bounds.Y + top, CaretWidth, lineHeight), new CornerRadii(0)),
            Paint.Solid(ink.Resolve(mode, contrast)));
}
