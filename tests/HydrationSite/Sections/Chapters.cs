using eQuantic.UI.Primitives;

namespace HydrationSite.Sections;

/// <summary>A bar pinned at the top, then three chapters taller than most windows, each a bookmark the bar links to.</summary>
public sealed class Chapters : StatelessComponent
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
