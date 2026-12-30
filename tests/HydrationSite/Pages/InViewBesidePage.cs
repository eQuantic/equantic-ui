using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A side bar pinned as tall as the window in the row that holds the chapters it brings into view (#676). It is over none of
/// them, and counted as a header it left them no room. The header of their own column covers them.
/// <c>tests/e2e/tests/node-in-view.spec.ts</c> reads where the chapter lands.
/// </summary>
[Page("/in-view/beside")]
public sealed class InViewBesidePage : StatelessComponent
{
    private readonly GlobalKey _chapter = new("chapter");

    public override VisualNode Build(ComponentContext context) =>
        Row(width: SizeValue.Fill, cross: CrossAlign.Start, children: [
            Pinned(Column(width: 200, height: SizeValue.WindowMinus(0), children: [
                Button("Chapter", onPressed: () => _chapter.EnsureVisible(vertical: ScrollAlignment.Start)),
            ])),
            Flexible(Column(width: SizeValue.Fill, children: [
                Pinned(new Box(new BoxStyle { Height = 48 }, Text("Contents"))),
                .. Enumerable.Range(0, 30).Select(i => new Box(new BoxStyle { Height = 100 }, Text($"Chapter {i}"))
                {
                    GlobalKey = i == 15 ? _chapter : null,
                }),
            ])),
        ]);
}
