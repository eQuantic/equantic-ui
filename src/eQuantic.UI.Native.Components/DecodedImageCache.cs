using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A host's decoded pictures (#3421), beside <see cref="IconRasterCache"/>: one RGBA texture per source, decoded once
/// while it is kept, so every frame draws the same instance and the renderer keeps it uploaded by identity. A source that
/// could not be read is kept too, as null, so it is not tried again at every frame.
/// <para>
/// What is kept has a budget, <see cref="BudgetBytes"/> and <see cref="MaxEntries"/>, the two Flutter's
/// <c>ImageCache</c> starts with, and what was drawn longest ago goes first. A photograph is some megabytes of pixels
/// whatever the size of its file, and a list of them grows for as long as somebody scrolls it.
/// </para>
/// <para>
/// It lets go when a frame ends, and never of what that frame drew, whatever the budget: what a screen shows would
/// otherwise be decoded again at every frame. So it holds the budget, or what the screen itself shows when that is more.
/// Not while a frame is drawn: a picture found then to be the oldest may be the next one the same frame draws. A host ends
/// its frames itself. Whoever hands a cache to <see cref="PhotonRealizer.Realize"/> calls <see cref="EndFrame"/> after it.
/// </para>
/// </summary>
public sealed class DecodedImageCache
{
    /// <summary>The bytes kept at most: 100 MiB, some sixteen photographs of 1536 by 1024.</summary>
    internal const long BudgetBytes = 100L * 1024 * 1024;

    /// <summary>The most sources kept, which is what bounds the ones that could not be read.</summary>
    internal const int MaxEntries = 1000;

    private readonly Dictionary<string, LinkedListNode<Entry>> _entries = new();
    private readonly LinkedList<Entry> _recency = new();
    private long _frame;

    /// <summary>The bytes kept now.</summary>
    internal long Bytes { get; private set; }

    /// <summary>The sources kept now, the ones that could not be read included.</summary>
    internal int Count => _entries.Count;

    private sealed class Entry(string source, TextureData? picture)
    {
        public string Source { get; } = source;
        public TextureData? Picture { get; } = picture;

        /// <summary>The pixels, and the text the source is known by: a <c>data:</c> address holds the file itself.</summary>
        public long Bytes { get; } = (picture?.Alpha.LongLength ?? 0) + (long)source.Length * sizeof(char);

        /// <summary>The last frame that drew it.</summary>
        public long Frame { get; set; }
    }

    /// <summary>The picture of <paramref name="source"/>, decoded by <paramref name="loader"/> when it is not kept, or null
    /// when it could not be read. The frame being drawn draws it from here on.</summary>
    internal TextureData? Get(IImageLoader loader, string source)
    {
        if (_entries.TryGetValue(source, out var hit))
        {
            _recency.Remove(hit);
            _recency.AddFirst(hit);
            hit.Value.Frame = _frame;
            return hit.Value.Picture;
        }
        var entry = new Entry(source, Decode(loader, source)) { Frame = _frame };
        _entries[source] = _recency.AddFirst(entry);
        Bytes += entry.Bytes;
        return entry.Picture;
    }

    /// <summary><paramref name="source"/> decoded, with nothing kept.</summary>
    internal static TextureData? Decode(IImageLoader loader, string source) =>
        loader.Load(source) is { } decoded ? TextureData.Rgba(decoded.Width, decoded.Height, decoded.Rgba) : null;

    /// <summary>The frame is drawn: what it did not draw goes, the longest undrawn first, until the rest is within the
    /// budget. Called once for each frame, after everything that draws from this cache, or it never lets go.</summary>
    public void EndFrame()
    {
        while ((Bytes > BudgetBytes || _entries.Count > MaxEntries)
            && _recency.Last is { } oldest && oldest.Value.Frame != _frame)
        {
            _recency.RemoveLast();
            _entries.Remove(oldest.Value.Source);
            Bytes -= oldest.Value.Bytes;
        }
        _frame++;
    }

    /// <summary>Drops every picture — see <see cref="TextRasterCache.Clear"/>.</summary>
    public void Clear()
    {
        _entries.Clear();
        _recency.Clear();
        Bytes = 0;
    }
}
