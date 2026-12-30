using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a code surface and a sheet offer and explain over what they draw (#1024): each is told the room it has for them,
/// and they are drawn in the overlay pass, whole, whatever clips the surface.
/// </summary>
internal sealed partial class EmitVisitor
{
    /// <summary>
    /// Tells a surface the window and the part of itself in sight, both in its own coordinates (<see cref="SurfaceRoom"/>):
    /// in every frame that draws it, so what opens next is built for a room already known. Only in a tree that is drawn
    /// again, as an <see cref="Primitives.InView"/> reports, and never for a surface squashed onto a line, which has no
    /// coordinates to say it in.
    /// </summary>
    private static void TellRoom(Action<SurfaceRoom>? told, in EmitState s)
    {
        if (told is null || !s.Press.ReportsInView) return;
        var box = s.Node.Bounds;
        var sight = Intersect(s.Motion.InSight, s.Input.Locate(box).Visible);
        if (s.Input.ToLayout(s.Motion.InSight.Inflate(-Anchored.ViewportInset)) is not { } window
            || s.Input.ToLayout(sight) is not { } shown) return;
        // The box around a turned rectangle runs past the surface: what is in sight of it is never more than its own box.
        shown = Intersect(shown, box);
        told(new SurfaceRoom(window with { X = window.X - box.X, Y = window.Y - box.Y },
            shown with { X = shown.X - box.X, Y = shown.Y - box.Y }));
    }

    /// <summary>Keeps what a surface offers and explains, the children after its first, for the overlay pass.</summary>
    private static void QueueOffers(in EmitState s)
    {
        if (s.Node.Children.Count < 2) return;
        s.Overlays.Add(new QueuedLayer(null, null, s.Press.InScrolledHeader, s.Press.CollapseFraction, StatesOfItsControl(s),
            s.Content, Offers: new SurfaceOffers(s, s.Builder.Place, s.Input.KeepOfferPlace())));
    }

    /// <summary>
    /// Draws what a surface kept (<see cref="QueueOffers"/>), each at the place the surface's own walk would have drawn it,
    /// and records its box as a panel: what it stands over takes no press and no pointer there. Its focus stops, shortcuts
    /// and live regions go back to where the surface stands in the document.
    /// </summary>
    internal void EmitOffers(SurfaceOffers offers, in QueuedLayer queued)
    {
        var s = offers.State;
        var press = s.Press;
        var surface = PositionOf(s.Node);
        var input = s.Input.Unclipped();
        var (sight, inHeader, collapse) = (press.Surface, press.InScrolledHeader, press.CollapseFraction);
        (press.Surface, press.InScrolledHeader, press.CollapseFraction) =
            (InViewSurface.Of(press.Window), queued.InScrolledHeader, queued.CollapseFraction);
        var states = press.Scope;
        press.Leave(queued.States);
        var since = input.PlaceInDocument;
        s.Builder.PushPlace(offers.Place);
        for (var i = 1; i < s.Node.Children.Count; i++)
        {
            var offered = s.Node.Children[i];
            var from = input.Mark;
            Emit(s with { Node = offered, Input = input });
            input.Add(new PanelLayer(offered.Bounds, PositionOf(offered), input.HitCount, from, surface));
        }
        s.Builder.Pop();
        (press.Surface, press.InScrolledHeader, press.CollapseFraction) = (sight, inHeader, collapse);
        press.Leave(states);
        input.ReturnTo(offers.Document, since);
    }
}
