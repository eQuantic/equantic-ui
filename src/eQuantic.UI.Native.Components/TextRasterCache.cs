using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Per-host cache of rasterized text blocks (W4): keyed by everything that shapes the pixels
/// EXCEPT color (the tint lives on the draw command, so light/dark share one raster). Instances
/// are stable across frames — the display-list texture table and the GPU upload cache both dedupe
/// by identity. Bounded: past a fixed number of rasters the least recently used goes, so a resize that
/// rasterizes a fluid heading at every width it passes through does not keep each of them.
/// </summary>
public sealed class TextRasterCache
{
    /// <summary>Fallback for callers that pass no cache (single-shot renders).</summary>
    public static readonly TextRasterCache Shared = new();

    /// <summary>The most rasters kept at once; a screen's text fits many times over.</summary>
    private const int MaxEntries = 4096;

    // Least recently used first out, so the text on screen stays while stale widths go.
    private readonly Dictionary<(string Content, TypeStyle Style, TypeScale TypeScale, float MaxWidth, int MaxLines, float Scale, TextAlignment Align),
        LinkedListNode<((string, TypeStyle, TypeScale, float, int, float, TextAlignment) Key, Entry? Raster)>> _entries = new();
    private readonly LinkedList<((string, TypeStyle, TypeScale, float, int, float, TextAlignment) Key, Entry? Raster)> _recency = new();

    /// <param name="Texture">The A8 coverage the draw command samples.</param>
    /// <param name="PadTop">Device pixels of ink ABOVE the line box (see <see cref="TextRaster"/>)
    /// — the draw rect rises by this much so the line box lands where layout put it.</param>
    /// <param name="PadRight">Device pixels of ink past the block's right edge (see <see cref="TextRaster"/>).</param>
    /// <param name="Colors">The pages of the glyphs with colours of their own; null for a text with none (#1073).</param>
    public sealed record Entry(TextureData Texture, int PadTop = 0, int PadRight = 0, IReadOnlyList<ColorGlyphTexture>? Colors = null)
    {
        /// <summary>The text's own width in device pixels, without the ink past it: what a caret after it is placed by.</summary>
        internal int TextWidth => Texture.Width - PadRight;
    }

    /// <param name="rasterizer">The platform text service that produces the raster on a miss.</param>
    /// <param name="content">The text to raster, which is part of the key.</param>
    /// <param name="style">The face it is drawn in — part of the key, since it changes the pixels.</param>
    /// <param name="typeScale">The person's text size in force (its factor and its function), part of the key.</param>
    /// <param name="maxWidth">The wrapping width in dp, rounded into the key.</param>
    /// <param name="maxLines">The line cap before ellipsis, part of the key.</param>
    /// <param name="scale">Device pixels per dp, part of the key.</param>
    /// <param name="align">Part of the KEY, not a detail of the draw: alignment changes the pixels
    /// (a centred block is as wide as its box and the short lines sit further in), so two
    /// alignments of one string are two rasters. Left out of the key, the first one drawn would be
    /// served to the other.
    /// <para>
    /// Required, like the rasterizer's own parameter and for the same reason. This is the seam the
    /// CALLERS come through, so a default here would be the one that matters: a new draw site would
    /// compile while quietly caching and drawing everything as <see cref="TextAlignment.Start"/> —
    /// which is precisely how the property came to be dropped in the first place.
    /// </para></param>
    public Entry? Get(ITextRasterizer rasterizer, string content, TypeStyle style, TypeScale typeScale,
        float maxWidth, int maxLines, float scale, TextAlignment align)
    {
        var key = (content, style, typeScale, MathF.Round(maxWidth, 1), maxLines, scale, align);
        if (_entries.TryGetValue(key, out var hit))
        {
            _recency.Remove(hit);
            _recency.AddFirst(hit);
            return hit.Value.Raster;
        }

        // A heading whose size follows the window (TypeStyle.Fluid), or a paragraph that wraps to it,
        // is a new key at every width a resize passes through; past the cap the least recently used
        // raster goes, rather than keeping each of them for the session or dropping the text on screen.
        if (_entries.Count >= MaxEntries && _recency.Last is { } oldest)
        {
            _recency.RemoveLast();
            _entries.Remove(oldest.Value.Key);
        }
        var raster = rasterizer.Rasterize(content, style, typeScale, maxWidth, maxLines, scale, align);
        var entry = raster is null || raster.Width <= 0 || raster.Height <= 0
            ? null
            : new Entry(new TextureData(raster.Width, raster.Height, raster.Alpha), raster.PadTop, raster.PadRight,
                raster.ColorPages is { Count: > 0 } pages ? pages.Select(page => new ColorGlyphTexture(page)).ToArray() : null);
        _entries[key] = _recency.AddFirst((key, entry));
        return entry;
    }

    /// <summary>Drops every entry — hot reload's cue: a patched rasterizer or an edited style
    /// would otherwise keep serving yesterday's pixels under today's keys.</summary>
    public void Clear()
    {
        _entries.Clear();
        _recency.Clear();
    }
}
