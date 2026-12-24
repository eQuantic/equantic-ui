using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Per-host cache of rasterized icon glyphs (W4): keyed by glyph VALUE (IconGlyph is a record
/// struct) + the PIXELS it covers and where its box stands in them (<see cref="CurvePixels"/>, because
/// a figure need not be square and a scale puts it on a fraction of a pixel) — never by
/// color, the tint lives on the draw command. Stable instances
/// feed the display-list texture table and the GPU upload cache (identity dedupe).
/// <para>
/// A curve whose scale animates covers other pixels at every frame, so the bytes kept are bounded too:
/// past <see cref="PatternTileCache.BudgetBytes"/> the least recently used go, except those of the frame
/// being drawn, which the next frame asks for again.
/// </para>
/// </summary>
public sealed class IconRasterCache
{
    /// <summary>Fallback for callers that pass no cache (single-shot renders).</summary>
    public static readonly IconRasterCache Shared = new();

    /// <summary>The most rasters kept at once; a screen's icons fit many times over.</summary>
    private const int MaxEntries = 512;

    // Least recently used first out: a drawing that fills its parent is rasterized at every width
    // a resize passes through, and those stale widths are what goes, while the shapes on screen
    // (re-used every frame) stay. Clearing everything at the cap would rasterize a drawing of more
    // shapes than the cap holds all over again, every frame.
    private readonly Dictionary<(IconGlyph Glyph, CurvePixels Pixels), LinkedListNode<Entry>> _entries = new();
    private readonly LinkedList<Entry> _recency = new();
    private long _frame;

    /// <summary>The bytes of coverage kept now.</summary>
    internal long Bytes { get; private set; }

    private sealed class Entry((IconGlyph, CurvePixels) key, TextureData? raster)
    {
        public (IconGlyph, CurvePixels) Key { get; } = key;
        public TextureData? Raster { get; } = raster;
        public long Bytes => Raster?.Alpha.Length ?? 0;

        /// <summary>The last frame that drew it.</summary>
        public long Frame { get; set; }
    }

    /// <summary>A new frame starts: what the last one drew may go from here on, if the budget asks.</summary>
    internal void BeginFrame() => _frame++;

    /// <summary>The coverage of <paramref name="glyph"/> on <paramref name="pixels"/>, or null when the rasterizer made
    /// none.</summary>
    internal TextureData? Get(IIconRasterizer rasterizer, IconGlyph glyph, in CurvePixels pixels)
    {
        var key = (glyph, pixels);
        if (_entries.TryGetValue(key, out var hit))
        {
            _recency.Remove(hit);
            _recency.AddFirst(hit);
            hit.Value.Frame = _frame;
            return hit.Value.Raster;
        }

        if (_entries.Count >= MaxEntries) DropOldest();
        // The pixels are the raster's whole size, so the rasterizer is asked for them at a scale of 1.
        var raster = rasterizer.Rasterize(pixels.Framed(glyph), pixels.Width, pixels.Height, 1);
        if (raster is not null) pixels.Bound(raster.Alpha);
        var entry = new Entry(key, raster is null || raster.Width <= 0 || raster.Height <= 0
            ? null
            : new TextureData(raster.Width, raster.Height, raster.Alpha)) { Frame = _frame };
        _entries[key] = _recency.AddFirst(entry);
        Bytes += entry.Bytes;
        while (Bytes > PatternTileCache.BudgetBytes && _recency.Last is { } oldest && oldest.Value.Frame != _frame) DropOldest();
        return entry.Raster;
    }

    private void DropOldest()
    {
        if (_recency.Last is not { } oldest) return;
        _recency.RemoveLast();
        _entries.Remove(oldest.Value.Key);
        Bytes -= oldest.Value.Bytes;
    }

    /// <summary>Drops every entry — see <see cref="TextRasterCache.Clear"/>.</summary>
    public void Clear()
    {
        _entries.Clear();
        _recency.Clear();
        Bytes = 0;
    }
}
