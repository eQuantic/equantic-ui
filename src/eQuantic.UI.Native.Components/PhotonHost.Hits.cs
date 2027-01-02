using System.Diagnostics;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The one hit test of a frame (#2923). What lies under a point is read once, from every node the frame drew, in paint order
/// (<see cref="PointerTarget"/>), and the listeners, the gesture detectors, a press, a gesture, the hover, the cursor and what
/// takes a carried item or files all ask it, so the page has one answer to what is in front there. What draws or answers keeps
/// the pointer from what it is drawn over, as Flutter's <c>hitTestSelf</c> and the browser's hit test do; a layout's empty
/// space lets it through.
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>How far two boxes may run into each other and still stand side by side, in dp: what the arithmetic of a
    /// layout is off by.</summary>
    private const float Beside = 0.01f;

    /// <summary>What lies under <see cref="_underAt"/> in <see cref="_underFrame"/>, kept because every lookup of one event
    /// asks for the same point.</summary>
    private readonly List<ListenerHits.Under> _under = [];
    private RealizeResult? _underFrame;
    private Point _underAt;

    /// <summary>The frame's nodes under <paramref name="point"/>, in paint order, but for what an anchored panel stands over
    /// there (#2321).</summary>
    private List<ListenerHits.Under> Under(Point point)
    {
        if (ReferenceEquals(_underFrame, _lastFrame) && _underAt == point) return _under;
        _under.Clear();
        _underFrame = _lastFrame;
        _underAt = point;
        if (_lastFrame is not { PointerTargets: var targets }) return _under;
        for (var i = 0; i < targets.Count; i++)
            if (PointIn(targets, i, targets[i].Visible, point))
                _under.Add(new ListenerHits.Under(i, targets[i].End, targets[i].Solid, targets[i].Behavior));
        return _under;
    }

    /// <summary>
    /// Whether something in front keeps the pointer at <paramref name="point"/> from the region of the node at
    /// <paramref name="at"/>, drawn in <paramref name="drawn"/>: a node painted after it and no part of it, that draws or
    /// answers under the point and stands over the region. A target that reaches beyond its box (the slop a control keeps, §08)
    /// keeps the point from what is drawn beside the control, a label or a card, and not from what is drawn over it.
    /// An item that is <paramref name="carried"/> is dimmed where it stood and keeps its place from nothing, and the scrim
    /// that hears a press outside an open panel lets it out, since it was picked up already.
    /// </summary>
    private bool Hidden(Element at, Rect drawn, Point point, Element? carried = null)
    {
        var under = Under(point);
        var targets = _lastFrame!.PointerTargets;
        var own = -1;
        var item = carried is null ? -1 : TargetOf(targets, carried);
        for (var i = under.Count - 1; i >= 0; i--)
        {
            if (!under[i].Stops) continue;
            var front = under[i].Start;
            if (carried is not null && (targets[front].Scrim || (item >= 0 && StandsIn(targets, front, item)))) continue;
            if (own < 0 && (own = TargetOf(targets, at)) < 0)
            {
                Debug.Fail($"A {at.Configuration?.GetType().Name} has a region and the frame drew no such node (#2923).");
                return false;
            }
            if (front <= own || StandsIn(targets, front, own)) return false;
            if (StandsOver(targets[front].Visible, drawn)) return true;
        }
        return false;
    }

    /// <summary>The entry of the node at <paramref name="at"/>, from the last painted back, since what is asked about is
    /// near what is in front; -1 for one the frame did not draw.</summary>
    private static int TargetOf(IReadOnlyList<PointerTarget> targets, Element at)
    {
        for (var i = targets.Count - 1; i >= 0; i--)
            if (ReferenceEquals(targets[i].Element, at)) return i;
        return -1;
    }

    /// <summary>Whether the entry at <paramref name="index"/> is drawn in the one at <paramref name="around"/>, at any
    /// depth.</summary>
    private static bool StandsIn(IReadOnlyList<PointerTarget> targets, int index, int around)
    {
        while (index > around) index = targets[index].Around;
        return index == around;
    }

    /// <summary>Whether <paramref name="front"/> covers any of <paramref name="drawn"/>. A box with no area is out of sight,
    /// behind an edge that clips it, and has nothing beside it.</summary>
    private static bool StandsOver(Rect front, Rect drawn) =>
        drawn.Width <= 0 || drawn.Height <= 0
        || (MathF.Min(front.Right, drawn.Right) - MathF.Max(front.Left, drawn.Left) > Beside
            && MathF.Min(front.Bottom, drawn.Bottom) - MathF.Max(front.Top, drawn.Top) > Beside);

    /// <summary>The position of the node that registered the <paramref name="index"/>th region of
    /// <paramref name="regions"/>, one of the frame's lists.</summary>
    private static Element? RegisteredBy(object regions, int index)
    {
        switch (regions)
        {
            case IReadOnlyList<HitRegion> hits: return hits[index].Element;
            case IReadOnlyList<HoverRegion> hovers: return hovers[index].Element;
            case IReadOnlyList<CursorRegion> cursors: return cursors[index].Element;
            case IReadOnlyList<TextRegion> texts: return texts[index].Element;
            case IReadOnlyList<LinkRegion> links: return links[index].Element;
            case IReadOnlyList<CodeRegion> codes: return codes[index].Element;
            case IReadOnlyList<SheetRegion> sheets: return sheets[index].Element;
            case IReadOnlyList<ScrollRegion> scrolls: return scrolls[index].Element;
            case IReadOnlyList<TableRegion> tables: return tables[index].Element;
            case IReadOnlyList<DragRegion> drags: return drags[index].Element;
            case IReadOnlyList<CanvasRegion> canvases: return canvases[index].Element;
            case IReadOnlyList<ContextRegion> contexts: return contexts[index].Element;
            case IReadOnlyList<SortRegion> sorts: return sorts[index].Element;
            case IReadOnlyList<DropRegion> drops: return drops[index].Element;
        }
        // Any other list escapes what is drawn over it: a debug build says so where it happens, as Before does of a panel.
        Debug.Fail($"Covers was handed a {regions.GetType().Name} that says no position (#2923).");
        return null;
    }
}
