using System.Globalization;

namespace eQuantic.UI.Native.Framework;

/// <summary>A glyph's viewBox as numbers, "minX minY width height", invariant: a comma is SVG's separator.</summary>
internal readonly record struct GlyphViewBox(float MinX, float MinY, float Width, float Height)
{
    /// <summary>Reads <paramref name="viewBox"/>; false when it is not four numbers with an area.</summary>
    public static bool TryRead(string viewBox, out GlyphViewBox box)
    {
        box = default;
        var parts = viewBox.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4
            || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var minX)
            || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var minY)
            || !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var width)
            || !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var height)
            || width <= 0 || height <= 0)
            return false;
        box = new GlyphViewBox(minX, minY, width, height);
        return true;
    }

    /// <summary>The viewBox as every rasterizer reads it: four numbers with a space between them.</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{MinX:R} {MinY:R} {Width:R} {Height:R}");
}
