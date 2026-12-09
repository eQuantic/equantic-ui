using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A scroll view composed of <see cref="Sliver"/>s, each building only what is in view (Flutter's
/// <c>CustomScrollView</c>, #2065). In its build it lays the slivers out in order from the <see cref="ScrollView"/>'s
/// offset and viewport, each after the extents of those before it, and writes what each builds, a spacer standing for
/// what it does not: the content keeps the extent of every sliver whole, so the scrollbar and the farthest offset are
/// what a fully built content would give.
/// <para>
/// The windows converge rather than block, as <see cref="ListView"/>'s always have: the first frame builds against a
/// viewport guess, the realized frame reports the true viewport and offset through the scroll view's out-channels, and
/// the next frame builds the corrected windows. It builds again only when a sliver's built range moves, so pixels
/// scroll without a build. The protocol runs here, in the build pass, rather than in layout: the difference from
/// Flutter the parity table states.
/// </para>
/// </summary>
public sealed class CustomScrollView : StatefulComponent
{
    private float _offset;
    private float _viewport;
    private IReadOnlyList<SliverGeometry> _built = [];

    public CustomScrollView(IReadOnlyList<Sliver> slivers)
    {
        Slivers = slivers;
    }

    public IReadOnlyList<Sliver> Slivers { get; private set; }

    /// <summary>How far beyond each edge of the viewport the view keeps content built, in points: a scroll shows
    /// content instead of a blank margin while the next window builds. Flutter's <c>cacheExtent</c>, and its default.
    /// <para>
    /// Backed by a field, so <see cref="AdoptConfig"/> can carry it, as are the width and the height: this instance is
    /// kept across the parent's rebuilds, and an <c>init</c> accessor cannot be written from there.
    /// </para>
    /// </summary>
    public float CacheExtent { get => _cacheExtent; init => _cacheExtent = value; }

    public SizeValue Width { get => _width; init => _width = value; }
    public SizeValue Height { get => _height; init => _height = value; }

    /// <summary>The viewport the first frame builds against, before the realized frame reports it: a spare screenful.
    /// <see cref="ListView"/> states its own, a dozen of its rows.</summary>
    internal float ViewportGuess { get => _viewportGuess; init => _viewportGuess = value; }

    private float _cacheExtent = 250;
    private SizeValue _width;
    private SizeValue _height;
    private float _viewportGuess = 800;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not CustomScrollView fresh) return;
        Slivers = fresh.Slivers;
        _cacheExtent = fresh.CacheExtent;
        _width = fresh.Width;
        _height = fresh.Height;
        _viewportGuess = fresh.ViewportGuess;
    }

    /// <summary>Each sliver's constraints and geometry at <paramref name="offset"/> in a viewport of
    /// <paramref name="viewport"/> points, in order, each placed after the extents of those before it.</summary>
    private List<(SliverConstraints Constraints, SliverGeometry Geometry)> LayOut(float offset, float viewport)
    {
        var laid = new List<(SliverConstraints, SliverGeometry)>();
        var start = 0f;
        foreach (var sliver in Slivers)
        {
            // How far below the viewport's top the sliver starts: what it has left of the viewport, and of the cache
            // beyond the viewport's far edge, is what remains past that gap.
            var gap = Math.Max(0, start - offset);
            var constraints = new SliverConstraints(
                ScrollOffset: Math.Max(0, offset - start),
                RemainingPaintExtent: Math.Max(0, viewport - gap),
                RemainingCacheExtent: Math.Max(0, viewport + CacheExtent - gap),
                ViewportExtent: viewport,
                CacheExtent: CacheExtent);
            var geometry = sliver.Layout(constraints);
            laid.Add((constraints, geometry));
            start += geometry.ScrollExtent;
        }
        return laid;
    }

    private float Viewport() => _viewport > 0 ? _viewport : ViewportGuess;

    private void OnScrolled(float offset)
    {
        _offset = offset;
        var laid = LayOut(offset, Viewport());
        // Pixels moved: a build only when some sliver's built range did too.
        if (SameRanges(laid)) return;
        SetState(() => { });
    }

    private bool SameRanges(List<(SliverConstraints Constraints, SliverGeometry Geometry)> laid)
    {
        if (laid.Count != _built.Count) return false;
        for (var i = 0; i < laid.Count; i++)
            if (laid[i].Geometry.FirstBuilt != _built[i].FirstBuilt || laid[i].Geometry.LastBuilt != _built[i].LastBuilt)
                return false;
        return true;
    }

    private void OnViewportChanged(float viewport)
    {
        if (Math.Abs(viewport - _viewport) < 0.5f) return;
        SetState(() => _viewport = viewport);
    }

    public override VisualNode Build(ComponentContext context)
    {
        var laid = LayOut(_offset, Viewport());
        var built = new List<SliverGeometry>();
        foreach (var sliver in laid) built.Add(sliver.Geometry);
        _built = built;

        // One sliver is the scroll view's content as it stands; several are stacked along the axis in order.
        VisualNode content;
        if (Slivers.Count == 1) content = Slivers[0].Build(laid[0].Constraints);
        else
        {
            var stacked = new Column { Width = SizeValue.Fill };
            for (var i = 0; i < Slivers.Count; i++)
                stacked.Add(Slivers[i].Build(laid[i].Constraints));
            content = stacked;
        }

        return new ScrollView(content)
        {
            Width = Width,
            Height = Height,
            OnScrolled = OnScrolled,
            OnViewportChanged = OnViewportChanged,
        };
    }
}
