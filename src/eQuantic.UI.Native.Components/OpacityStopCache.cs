using System.Runtime.CompilerServices;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Per-host cache of the stop textures an <see cref="OpacityMask"/> draws with (#1938), beside
/// <see cref="PatternTileCache"/>: one <see cref="TextureFormat.R32Float"/> texture per distinct list of resolved
/// stops, keyed by the list's VALUE (<see cref="StopsKey"/>), so two masks that write the same stops share one
/// texture and a mask that does not change hands the renderer the same instance every frame, which it keeps
/// uploaded by identity. A steady page uploads nothing; a new mask costs one upload of 8 bytes a stop.
/// <para>
/// A mask instance seen before is answered without hashing, through a <see cref="ConditionalWeakTable{TKey, TValue}"/>
/// in front, which lets the instance go with its tree. The least recently used entry leaves past
/// <see cref="MaxEntries"/>.
/// </para>
/// <para>
/// One lock guards it: <see cref="Shared"/> is process-wide, every hit moves its entry in the recency list, and two
/// renders on two threads (two windows, or tests in parallel) would otherwise corrupt the list and the dictionary.
/// </para>
/// </summary>
public sealed class OpacityStopCache
{
    /// <summary>Fallback for callers that pass no cache (single-shot renders), as <see cref="PatternTileCache.Shared"/> is.</summary>
    public static readonly OpacityStopCache Shared = new();

    /// <summary>How many distinct stop lists are kept: an entry is 16 bytes a stop drawn (its key and its texture),
    /// and a list draws at most <see cref="MaskStops.MaxCount"/>.</summary>
    internal const int MaxEntries = 256;

    private sealed class Entry(StopsKey key, TextureData texture)
    {
        public StopsKey Key { get; } = key;
        public TextureData Texture { get; } = texture;
        public LinkedListNode<Entry>? Node { get; set; }
    }

    private readonly Lock _gate = new();
    private readonly ConditionalWeakTable<OpacityGradient, Entry> _byInstance = new();
    private readonly Dictionary<StopsKey, Entry> _entries = new();
    private readonly LinkedList<Entry> _recency = new();

    /// <summary>How many stop textures this cache has made, for the tests: one per distinct list of stops.</summary>
    internal int Created
    {
        get
        {
            lock (_gate) return _created;
        }
    }

    private int _created;

    /// <summary>How many distinct stop lists are kept now.</summary>
    internal int Count
    {
        get
        {
            lock (_gate) return _entries.Count;
        }
    }

    /// <summary>The stop texture of <paramref name="gradient"/>'s resolved stops, made the most recently used.</summary>
    internal TextureData For(OpacityGradient gradient) => For(gradient, null);

    /// <summary>The same, with the key's hash chosen by the caller: a test makes two lists collide on it.</summary>
    internal TextureData For(OpacityGradient gradient, int? hash)
    {
        lock (_gate) return Locked(gradient, hash);
    }

    private TextureData Locked(OpacityGradient gradient, int? hash)
    {
        if (_byInstance.TryGetValue(gradient, out var known) && known.Node is not null)
        {
            Touch(known);
            return known.Texture;
        }
        // The count is set against what a texture holds BEFORE anything is allocated for the list: the key and the
        // texture are made of the stops drawn, which past MaskStops.MaxCount are the resampled ones.
        var stops = new MaskStops(gradient.Resolved);
        var key = StopsKey.Of(stops, hash);
        if (!_entries.TryGetValue(key, out var entry))
        {
            entry = new Entry(key, stops.Texture());
            _created++;
            _entries[key] = entry;
            entry.Node = _recency.AddFirst(entry);
            while (_entries.Count > MaxEntries && _recency.Last is { } oldest)
            {
                _recency.RemoveLast();
                oldest.Value.Node = null;
                _entries.Remove(oldest.Value.Key);
            }
        }
        else
        {
            Touch(entry);
        }
        _byInstance.AddOrUpdate(gradient, entry);
        return entry.Texture;
    }

    /// <summary>Drops every texture — see <see cref="PatternTileCache.Clear"/>.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            foreach (var entry in _recency) entry.Node = null;
            _entries.Clear();
            _recency.Clear();
            _byInstance.Clear();
        }
    }

    private void Touch(Entry entry)
    {
        _recency.Remove(entry.Node!);
        _recency.AddFirst(entry.Node!);
    }
}
