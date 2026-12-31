using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page whose window is filled by a view that scrolls in its place, as an app shell's is, under a floating bar (#676): the
/// view cuts a row wider than itself, whose far end a person cannot scroll to.
/// <c>tests/e2e/tests/node-in-view.spec.ts</c> reads where its line lands.
/// </summary>
[Page("/in-view/filled")]
public sealed class InViewFilledPage : StatefulComponent
{
    private readonly GlobalKey _line = new("line");
    private readonly GlobalKey _cut = new("cut");

    public override VisualNode Build(ComponentContext context) =>
        ScrollView(Column(children: [
            new Pinned(Box(new BoxStyle { Height = InViewPage.Bar, Background = context.Theme.Surface }, Row(gap: Space.S2, children: [
                Button("Line", onPressed: () => _line.EnsureVisible(vertical: ScrollAlignment.Start)),
                Button("Cut", onPressed: () => _cut.EnsureVisible()),
            ])),
                @float: true),
            Gap(900),
            new Box(new BoxStyle { Height = 30 }, Text("The line")) { GlobalKey = _line },
            Gap(900),
            Row(children: [
                new Box(new BoxStyle { Width = 3000, MinWidth = 3000, Height = 30 }),
                new Box(new BoxStyle { Width = 100, MinWidth = 100, Height = 30 }, Text("The cut end")) { GlobalKey = _cut },
            ]),
            Gap(900),
        ]), width: SizeValue.Fill, height: SizeValue.WindowMinus(0));
}
