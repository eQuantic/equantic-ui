using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A box's list of shadows read in place (#2482), the first on top: its own <see cref="BoxStyle.Shadows"/> and then the
/// shadows of its elevation, as the web's <c>box-shadow</c> writes them. Nothing is copied into a list, so a frame draws a
/// shadowed box without forming one (the gliding scene's ceiling, <c>PerfHarnessTests</c>).
/// </summary>
internal readonly record struct BoxShadows(IReadOnlyList<ShadowSpec>? Own, IReadOnlyList<ShadowSpec>? Elevation,
    ThemeMode Mode, ContrastLevel Contrast)
{
    internal static BoxShadows Of(IAppTheme theme, int elevation, IReadOnlyList<ShadowSpec>? shadows, ThemeMode mode,
        ContrastLevel contrast) => new(shadows, elevation > 0 ? theme.Elevation(elevation) : null, mode, contrast);

    private int Count => (Own?.Count ?? 0) + (Elevation?.Count ?? 0);

    private ShadowSpec At(int index)
    {
        var own = Own?.Count ?? 0;
        return index < own ? Own![index] : Elevation![index - own];
    }

    private ShadowLayer Layer(in ShadowSpec spec) => new(spec.Inner, spec.OffsetX, spec.OffsetY, spec.Blur, spec.Spread,
        spec.Color.Resolve(Mode, Contrast));

    /// <summary>How many shadows of one kind the list draws.</summary>
    internal int CountOf(bool inner)
    {
        var count = 0;
        for (var i = 0; i < Count; i++)
        {
            var spec = At(i);
            if (spec.Inner == inner && !spec.IsNone) count++;
        }
        return count;
    }

    /// <summary>The shadow at <paramref name="position"/> among those of its kind the list draws, or null past the last.</summary>
    internal ShadowLayer? LayerOf(bool inner, int position)
    {
        for (var i = 0; i < Count; i++)
        {
            var spec = At(i);
            if (spec.Inner != inner || spec.IsNone) continue;
            if (position-- == 0) return Layer(spec);
        }
        return null;
    }

    /// <summary>The shadows of one kind, painted from the last to the first, so the first is on top: outer ones around
    /// <paramref name="box"/>, inner ones inside it, which is then the padding box. <paramref name="covered"/> is the alpha
    /// of what the box paints over its own edge.</summary>
    internal void Paint(DisplayListBuilder builder, in RRect box, bool inner, float covered = 0)
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            var spec = At(i);
            if (spec.Inner != inner || spec.IsNone) continue;
            Layer(spec).Paint(builder, box, covered);
        }
    }

    /// <summary>The list as layers, for a look that blends two of them (<see cref="CollapsedLook"/>).</summary>
    internal List<ShadowLayer> Layers()
    {
        var layers = new List<ShadowLayer>(Count);
        for (var i = 0; i < Count; i++)
        {
            var spec = At(i);
            if (!spec.IsNone) layers.Add(Layer(spec));
        }
        return layers;
    }
}
