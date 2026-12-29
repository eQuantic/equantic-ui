using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose panel is on its way to a row when what stands above it grows, and says so in its correction
/// (<see cref="ScrollView.OffsetCorrection"/>, #676). <c>tests/e2e/tests/node-in-view.spec.ts</c> reads where the row lands.
/// </summary>
[Page("/in-view/grown")]
public sealed class InViewGrownPage : StatefulComponent
{
    /// <summary>How much what stands above grows by at each press.</summary>
    public const float Growth = 80;

    private readonly GlobalKey _row = new("row");
    private float _grown;

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Row(gap: Space.S2, children: [
            Button("Row", onPressed: () => _row.EnsureVisible(vertical: ScrollAlignment.Start)),
            Button("Grow", onPressed: () => SetState(() => _grown += Growth)),
        ]),
        ScrollView(Column(children: [
            new Box(new BoxStyle { Height = 100 + _grown }, Text("What grows")),
            .. Enumerable.Range(0, 60).Select(i => new Box(new BoxStyle { Height = 50 }, Text($"Row {i}"))
            {
                GlobalKey = i == 40 ? _row : null,
            }),
        ]), height: 300, offsetCorrection: _grown),
    ]);
}
