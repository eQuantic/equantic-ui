using System.Runtime.CompilerServices;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The stop tables gradients draw with (#2528), beside <see cref="OpacityStopCache"/> and keyed as it is, by the VALUE
/// of the stops in the frame's mode and contrast (<see cref="StopsKey"/>): two gradients that resolve to the same stops
/// share one table, and a gradient rebuilt every frame hands the renderer the table it uploaded before. A gradient
/// instance seen before is answered without reading its stops, through a
/// <see cref="ConditionalWeakTable{TKey, TValue}"/> in front, which lets the instance go with its tree. The least
/// recently used table leaves past <see cref="MaxEntries"/>.
/// <para>
/// One lock guards it: <see cref="Shared"/> is process-wide, every hit moves its entry in the recency list, and two
/// renders on two threads would otherwise corrupt the list and the dictionary.
/// </para>
/// </summary>
internal sealed class ColorStopCache
{
    public static readonly ColorStopCache Shared = new();

    /// <summary>How many distinct stop tables are kept: a table is 20 bytes a stop drawn.</summary>
    internal const int MaxEntries = 256;

    private readonly Lock _gate = new();
    private readonly Dictionary<StopsKey, LinkedListNode<(StopsKey Key, ColorStops Stops)>> _entries = new();
    private readonly LinkedList<(StopsKey Key, ColorStops Stops)> _recency = new();
    private readonly ConditionalWeakTable<Gradient,
        Dictionary<(ThemeMode, ContrastLevel), LinkedListNode<(StopsKey Key, ColorStops Stops)>>> _byInstance = new();

    /// <summary>How many tables are kept now.</summary>
    internal int Count
    {
        get
        {
            lock (_gate) return _entries.Count;
        }
    }

    /// <summary>The table of <paramref name="gradient"/>'s stops in <paramref name="mode"/> at
    /// <paramref name="contrast"/>, made the most recently used.</summary>
    public ColorStops For(Gradient gradient, ThemeMode mode, ContrastLevel contrast)
    {
        lock (_gate)
        {
            var seen = _byInstance.GetValue(gradient, static _ => []);
            // A node taken out of the list is an evicted table: it is made again.
            if (seen.TryGetValue((mode, contrast), out var known) && known.List is not null) return Touch(known);

            var stops = new ColorStops([.. gradient.Sampled(mode, contrast)
                .Select(stop => new ColorStop(stop.Color.Resolve(mode, contrast), stop.Offset!.Value))]);
            var key = StopsKey.Of(stops);
            if (!_entries.TryGetValue(key, out var node))
            {
                node = _recency.AddFirst((key, stops));
                _entries[key] = node;
                while (_entries.Count > MaxEntries && _recency.Last is { } oldest)
                {
                    _recency.RemoveLast();
                    _entries.Remove(oldest.Value.Key);
                }
            }
            seen[(mode, contrast)] = node;
            return Touch(node);
        }
    }

    private ColorStops Touch(LinkedListNode<(StopsKey Key, ColorStops Stops)> node)
    {
        _recency.Remove(node);
        _recency.AddFirst(node);
        return node.Value.Stops;
    }
}
