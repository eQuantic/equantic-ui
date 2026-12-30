using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A board two fingers on a trackpad move and enlarge (#1662), which says what it heard: how far it moved, how large it is and
/// how many times a wheel turned over it. <c>tests/e2e/tests/trackpad.spec.ts</c> swipes and pinches it.
/// </summary>
[Page("/board")]
public sealed class BoardPage : StatefulComponent
{
    private Point _at = new(0, 0);
    private float _size = 1;
    private float _sizeBefore = 1;
    private int _turns;
    private string _phase = "still";

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S4, children: [
            Text($"The board is {_phase} at {_at.X:0}, {_at.Y:0}, {_size:0.00} times its size, after {_turns} turns of a wheel."),
            Row(children: [
                Listener(
                    Semantics(
                        Box(new BoxStyle
                        {
                            Width = 240,
                            Height = 160,
                            Background = context.Theme.Colors(Variant.Primary).Base,
                        }),
                        label: "The board"),
                    onPointerScroll: _ => SetState(() => _turns++),
                    onPointerPanZoomStart: _ => SetState(() =>
                    {
                        _phase = "held";
                        _sizeBefore = _size;
                    }),
                    onPointerPanZoomUpdate: e => SetState(() =>
                    {
                        _at = new Point(_at.X + e.PanZoom.PanDelta.X, _at.Y + e.PanZoom.PanDelta.Y);
                        _size = _sizeBefore * e.PanZoom.Scale;
                    }),
                    onPointerPanZoomEnd: _ => SetState(() => _phase = "still")),
            ]),
        ]);
}
