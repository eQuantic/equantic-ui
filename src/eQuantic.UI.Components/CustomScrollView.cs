using System;
using System.Collections.Generic;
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
/// the next frame builds the corrected windows. The viewport is reported as a <see cref="Size"/>: its extent along the
/// axis is what a sliver's window is measured in, and its extent across it is the
/// <see cref="SliverConstraints.CrossAxisExtent"/> every sliver is handed. It builds again only when a sliver's built
/// range moves or the viewport's size changes, so pixels scroll without a build. The protocol runs here, in the build pass, rather than in layout: the difference from
/// Flutter the parity table states.
/// </para>
/// <para>
/// A box (<see cref="SliverToBoxAdapter"/>) states no extent: it is measured where it stands, and the view keeps what it
/// measured. A report builds again only when a built range moves or the offset has to be corrected: when the box stood
/// wholly above what is in view, the view moves its offset by what the box grew by
/// (<see cref="ScrollView.OffsetCorrection"/>), so what is being read stays put (#2067).
/// </para>
/// </summary>
public sealed class CustomScrollView : StatefulComponent
{
    private float _offset;
    private Size _viewport;
    private IReadOnlyList<SliverGeometry> _built = [];
    private SliverSequence _sequence;
    private SliverContext? _sliverContext;
    private readonly SliverExtents _extents;
    private float _correction;
    private float _delivered;

    public CustomScrollView(IReadOnlyList<Sliver> slivers)
    {
        Slivers = slivers;
        _sequence = new SliverSequence(slivers);
        _extents = new SliverExtents(OnMeasured);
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

    /// <summary>The viewport the first frame builds against when the view states no fixed height, before the realized
    /// frame reports it: a spare screenful. <see cref="ListView"/> states its own, a dozen of its rows.</summary>
    internal float ViewportGuess { get => _viewportGuess; init => _viewportGuess = value; }

    /// <summary>The extent across the axis the first frame builds against when the view states no fixed width, before
    /// the realized frame reports it: a page served before the browser has measured anything still holds the first
    /// window of a sliver that lays content across the view, and the client corrects it on its first frame.</summary>
    internal float CrossAxisGuess { get => _crossAxisGuess; init => _crossAxisGuess = value; }

    private float _cacheExtent = 250;
    private SizeValue _width;
    private SizeValue _height;
    private float _viewportGuess = 800;
    private float _crossAxisGuess = 800;

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not CustomScrollView fresh) return;
        Slivers = fresh.Slivers;
        _sequence = new SliverSequence(fresh.Slivers);
        _cacheExtent = fresh.CacheExtent;
        _width = fresh.Width;
        _height = fresh.Height;
        _viewportGuess = fresh.ViewportGuess;
        _crossAxisGuess = fresh.CrossAxisGuess;
    }

    /// <summary>Each sliver's constraints and geometry at <paramref name="offset"/>, or at the farthest offset there is when
    /// the content ends before it. A grid made wider draws more columns and fewer rows, and the scroller brings the offset
    /// back only once that shorter content is drawn: laid out past its end, no row was in reach and the view stood empty
    /// for a frame.</summary>
    private List<(SliverConstraints Constraints, SliverGeometry Geometry)> LayOut(float offset, SliverContext context)
    {
        var laid = LayOutAt(offset, context);
        if (_viewport.Height <= 0) return laid;
        var extent = 0f;
        foreach (var sliver in laid) extent += sliver.Geometry.ScrollExtent;
        var farthest = Math.Max(0, extent - _viewport.Height);
        return offset > farthest ? LayOutAt(farthest, context) : laid;
    }

    /// <summary>Each sliver's constraints and geometry at <paramref name="offset"/>: the viewport is what a sliver
    /// starting at its top is handed.</summary>
    private List<(SliverConstraints Constraints, SliverGeometry Geometry)> LayOutAt(float offset, SliverContext context)
    {
        var viewport = MainAxisExtent();
        return _sequence.LayOut(
            new SliverConstraints(offset, 0, viewport, viewport + CacheExtent, viewport, CacheExtent, CrossAxisExtent()),
            context);
    }

    /// <summary>The viewport's extent along the axis: the one reported, or, until it is, the view's own height when it
    /// states a fixed one and the guess when it does not.</summary>
    private float MainAxisExtent()
    {
        if (_viewport.Height > 0) return _viewport.Height;
        return Height is { Kind: SizeKind.Fixed, Value: var height } ? height : ViewportGuess;
    }

    /// <summary>The viewport's extent across the axis: the one reported, or, until it is, the view's own width when it
    /// states a fixed one and the guess when it does not.</summary>
    private float CrossAxisExtent()
    {
        if (_viewport.Width > 0) return _viewport.Width;
        return Width is { Kind: SizeKind.Fixed, Value: var width } ? width : CrossAxisGuess;
    }

    private void OnScrolled(float offset)
    {
        // A correction is on its way with the next build, and the offset is counted as that build leaves it: a report
        // made before says where the view stood without it, and the one after where it went.
        if (Math.Abs(_correction - _delivered) >= 0.5f) return;
        _offset = offset;
        // The context of the last build: a scroll has no component context of its own, and the slivers lay out here with
        // the theme they were built in.
        var laid = LayOut(offset, _sliverContext!);
        // Pixels moved: a build only when some sliver's built range did too.
        if (SameRanges(laid)) return;
        SetState(() => { });
    }

    private bool SameRanges(List<(SliverConstraints Constraints, SliverGeometry Geometry)> laid)
    {
        if (laid.Count != _built.Count) return false;
        for (var i = 0; i < laid.Count; i++)
            if (!laid[i].Geometry.BuildsTheSameAs(_built[i])) return false;
        return true;
    }

    /// <summary>A report that moves either extent by half a point builds again: the height moves every sliver's window,
    /// and the width what every sliver lays across the view.</summary>
    private void OnViewportChanged(Size viewport)
    {
        if (Math.Abs(viewport.Width - _viewport.Width) < 0.5f && Math.Abs(viewport.Height - _viewport.Height) < 0.5f)
            return;
        SetState(() => _viewport = viewport);
    }

    /// <summary>A box was laid out at another extent than the view counted it at. When it stood wholly before what is in
    /// view, pinned headers counted, the view moves by the difference; in view or below, the offset stays, so opening a
    /// disclosure never moves it from under the finger. A first measurement is the same case, from 0.</summary>
    private void OnMeasured(string place, float extent)
    {
        var stood = _extents.StoodAt(place);
        var previous = _extents.ExtentAt(place);
        // A place no sliver asked about holds no box of this view's.
        if (stood is null || extent == previous) return;
        _extents.Keep(place, extent);
        if (stood.ScrollOffset > 0 && previous <= stood.ScrollOffset + stood.Overlap)
        {
            var grown = extent - previous;
            _correction += grown;
            // Moved now, so the next box to report is placed against the offset this one left.
            _offset = Math.Max(0, _offset + grown);
        }
        var laid = LayOut(_offset, _sliverContext!);
        if (SameRanges(laid) && Math.Abs(_correction - _delivered) < 0.5f) return;
        SetState(() => { });
    }

    public override VisualNode Build(ComponentContext context)
    {
        var sliverContext = new SliverContext(context.Theme) { Extents = _extents };
        _sliverContext = sliverContext;
        _extents.BeginBuild();
        var laid = LayOut(_offset, sliverContext);
        var built = new List<SliverGeometry>();
        foreach (var sliver in laid) built.Add(sliver.Geometry);
        _built = built;

        // Several slivers are stacked in the sequence's column. One is the view's content as it stands, so a list keeps
        // the one node it always had, unless what it built is a header: a header is held by the node that holds it, and
        // the view's own content is held by nothing. A lone header that was the content was never given the fraction it
        // has collapsed by on Photon (its pin reads what the content holds, never the content), while the web publishes
        // it from where the header is drawn. Measured in a browser: a pinned header that is the whole content has no room
        // to move, with the column or without it, so what the column settles is that both targets agree.
        VisualNode content;
        if (Slivers.Count == 1)
        {
            var lone = Slivers[0].Build(laid[0].Constraints, sliverContext.At(0, Slivers[0]));
            if (lone is Pinned)
            {
                var holder = SliverSequence.Holder();
                holder.Add(lone);
                content = holder;
            }
            else
            {
                content = lone;
            }
        }
        else
        {
            content = _sequence.Build(laid, sliverContext);
        }
        _extents.EndBuild();
        _delivered = _correction;

        return new ScrollView(content)
        {
            Width = Width,
            Height = Height,
            OffsetCorrection = _correction,
            OnScrolled = OnScrolled,
            OnViewportChanged = OnViewportChanged,
        };
    }
}
