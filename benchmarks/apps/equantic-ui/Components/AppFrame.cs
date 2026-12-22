using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace BenchBoard.Components;

/// <summary>The frame every page sits in: the title and the three links, each with the id the harness finds it by.</summary>
public sealed class AppFrame : StatelessComponent
{
    public AppFrame(string route, VisualNode child)
    {
        Route = route;
        Child = child;
    }

    public string Route { get; init; }
    public VisualNode Child { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        VisualNode Entry(string href, string label, string id) =>
            new Link(href, Text(label, TypeRole.Label, href == Route ? theme.Colors(Variant.Primary).Base : theme.TextSecondary,
                maxLines: 1))
            {
                Current = href == Route,
                Bookmark = id,
            };

        return Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S5),
            Background = theme.Background,
        },
        Column(gap: Space.S4, children: [
            Row(gap: Space.S5, cross: CrossAlign.Center, children: [
                Text("BenchBoard", TypeRole.Title, theme.TextPrimary, maxLines: 1, headingLevel: 1),
                Entry("/", "Items", "nav-home"),
                Entry("/grid", "Grid", "nav-grid"),
                Entry("/form", "Form", "nav-form"),
            ]),
            Child,
        ]));
    }
}
