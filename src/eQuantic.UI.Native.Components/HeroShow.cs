using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// One flight as Photon draws it (#1561): the picture of the Hero it goes to, or what a builder answers, over the page, and
/// the placeholder in that Hero's place.
/// </summary>
internal sealed class HeroShow : IDisposable
{
    private readonly HeroFlight _flight;
    private readonly HeroDrawing? _from;
    private readonly HeroDrawing? _to;
    private HeroAnswer? _shuttle;
    private HeroBuilt? _built;
    private (double Progress, float Width, float Height) _asked;
    private HeroAnswer? _placeholder;
    private readonly HeroBuilt? _standsIn;

    /// <param name="flight">The flight.</param>
    /// <param name="from">The Hero that left.</param>
    /// <param name="to">The Hero that arrives, drawn in this frame.</param>
    /// <param name="boundary">The window's boundary, which a builder's components build through.</param>
    public HeroShow(HeroFlight flight, HeroState from, HeroState to, ComponentBoundary boundary)
    {
        _flight = flight;
        To = to;
        if (flight.Fades) return;
        _to = EmitVisitor.Shared.PictureOf(to.Drawn, to.Place.Transform);
        if (flight.Shuttle is not null)
        {
            // The frame before this one drew it, and its tree is alive until this frame ends.
            _from = EmitVisitor.Shared.PictureOf(from.Drawn, from.Place.Transform);
            _shuttle = new HeroAnswer(boundary);
        }
        if (to.Node.Placeholder is { } placeholder)
        {
            var handed = new HeroPlaceholder(new Size(to.Drawn.Node.Bounds.Width, to.Drawn.Node.Bounds.Height),
                new HeroPicture(_to));
            _placeholder = new HeroAnswer(boundary);
            _standsIn = new HeroBuilt(() => placeholder(handed));
        }
    }

    /// <summary>The Hero the flight goes to.</summary>
    public HeroState To { get; }

    /// <summary>Draws the arriving Hero's place as the flight has it: faded in, or its placeholder, or nothing.</summary>
    public void DrawPlace(DisplayListBuilder frame, LayoutContext layout, double nowMs)
    {
        if (_flight.Fades)
        {
            Dispose();
            var child = frame.PictureFrom(To.Place.Index, To.End);
            frame.DrawAgain(To.Place, To.End, builder =>
            {
                builder.PushLayer((float)_flight.OpacityAt(nowMs));
                builder.DrawPicture(child, Matrix2D.Identity);
                builder.PopLayer();
            });
            return;
        }
        frame.DrawAgain(To.Place, To.End, _placeholder is null ? null : builder =>
        {
            if (_placeholder.Draw(_standsIn!, To.Drawn.Node.Bounds, To.Drawn, layout, builder, _to)) return;
            _placeholder.Dispose();
            _placeholder = null;
        });
    }

    /// <summary>Draws what flies, in the box it has at this frame, over all the frame drew.</summary>
    public void DrawShuttle(DisplayListBuilder frame, LayoutContext layout, double nowMs)
    {
        if (_flight.Fades) return;
        var box = _flight.BoxAt(To.Box, nowMs);
        if (box.IsEmpty) return;
        if (_shuttle is not null)
        {
            var asked = (_flight.ProgressAt(nowMs), box.Width, box.Height);
            // Asked once for one frame of the flight, and what it answered is drawn again while nothing moved.
            if (_built is null || _asked != asked)
            {
                _asked = asked;
                var handed = new HeroShuttle(asked.Item1, new Size(box.Width, box.Height), new HeroPicture(_from!),
                    new HeroPicture(_to!));
                _built = new HeroBuilt(() => _flight.Shuttle!(handed));
            }
            if (_shuttle.Draw(_built, box, To.Drawn, layout, frame, _from, _to)) return;
            _shuttle.Dispose();
            _shuttle = null;
        }
        _to!.Shows = true;
        _to.Fill(frame, box);
        _to.Shows = false;
    }

    /// <summary>The flight is over, or is a fade from here on: what its builders answered is taken down.</summary>
    public void Dispose()
    {
        _shuttle?.Dispose();
        _placeholder?.Dispose();
        _shuttle = _placeholder = null;
    }
}
