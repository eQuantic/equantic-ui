using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// Three lists the boxes around them draw upside down, mirrored top to bottom and on their side, each asked for a line far down it
/// (#3357). <c>tests/e2e/tests/node-in-view.spec.ts</c> reads how far each one scrolls and where its line lands.
/// </summary>
[Page("/in-view/turned")]
public sealed class InViewTurnedPage : StatelessComponent
{
    private readonly GlobalKey _turned = new("turned");
    private readonly GlobalKey _mirrored = new("mirrored");
    private readonly GlobalKey _aside = new("aside");

    public override VisualNode Build(ComponentContext context) => Column(children: [
        Row(gap: Space.S2, children: [Ask("Upside down", _turned), Ask("Mirrored", _mirrored), Ask("On its side", _aside)]),
        Gap(900),
        List("Upside down", _turned, Transform2D.Rotate(180)),
        Gap(900),
        List("Mirrored", _mirrored, Transform2D.Scale(1, -1)),
        Gap(900),
        List("On its side", _aside, Transform2D.Rotate(90)),
        Gap(900),
    ]);

    private static VisualNode Ask(string name, GlobalKey line) =>
        Button(name, onPressed: () => line.EnsureVisible(vertical: ScrollAlignment.Start));

    private static VisualNode List(string name, GlobalKey line, Transform2D turn) =>
        Box(new BoxStyle { Width = 400, Height = 300, Transform = turn }, ScrollView(Column(children: [
            Pinned(new Box(new BoxStyle { Height = 40 }, Text($"The header of {name}"))),
            .. Enumerable.Range(0, 60).Select(i => new Box(new BoxStyle { Height = 50 }, Text($"{name} {i}"))
            {
                GlobalKey = i == 30 ? line : null,
            }),
        ]), height: 300));
}
