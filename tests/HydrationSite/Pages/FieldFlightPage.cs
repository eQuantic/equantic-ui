using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>
/// A search field that flies from the foot of a page to its head, with the text it holds (#1561). Its edge follows that
/// text (#3010) by a rule that reads the control around it, which what flies is a copy taken out of, so only a browser
/// says that the copy is drawn as the field is. <c>tests/e2e/tests/hero-field.spec.ts</c> opens it.
/// </summary>
[Page("/field-flight")]
public sealed class FieldFlightPage : StatefulComponent
{
    private bool _open;

    public override VisualNode Build(ComponentContext context) =>
        Column(gap: Space.S4, children: [
            _open ? Field(context.Theme, 400, "at the head") : Text("A page with its search at the foot"),
            Button("Search", onPressed: () => SetState(() => _open = true)),
            _open ? Text("What the search found") : Field(context.Theme, 200, "at the foot"),
        ]);

    /// <summary>The field, in a control that holds nothing else: the Hero is around it, so its element is the box inside.</summary>
    private static VisualNode Field(IAppTheme theme, float width, string at) =>
        Hero("search", Control(Box(new BoxStyle
        {
            Width = width,
            Height = 48,
            Border = new Border(1, theme.Border),
            Populated = new StyleDiff { Border = new Border(4, theme.Colors(Variant.Success).Base) },
        }, TextEntry("tiles", label: "Search"))), new MotionSpec(400, Curve.Standard), key: at);
}
