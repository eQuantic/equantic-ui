using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A page a link reaches in the middle, under chrome that stays: a pinned bar, then chapters taller than most windows, each
/// a bookmark. Three defects of the site shared its shape (#100, #115, #237): the chapter a link names came to rest behind
/// the bar, or the page never moved. <c>tests/e2e/tests/bookmark-landing.spec.ts</c> reads where each chapter stops.
/// </summary>
[Page("/chapters")]
public sealed class ChaptersPage : StatelessComponent
{
    private static readonly string[] Names = ["one", "two", "three"];

    public override VisualNode Build(ComponentContext context) =>
        Column(width: SizeValue.Fill, children: [
            Pinned(Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Padding = EdgeInsets.All(Space.S4),
                Background = context.Theme.Surface,
            }, Row(gap: Space.S4, children: [
                .. Names.Select(name => Link($"#{name}", Text($"Go to {name}"))),
            ]))),
            .. Names.Select(name => new Box(new BoxStyle { Width = SizeValue.Fill, Height = 1200 },
                Text($"Chapter {name}", TypeRole.Heading)) { Bookmark = name }),
        ]);
}
