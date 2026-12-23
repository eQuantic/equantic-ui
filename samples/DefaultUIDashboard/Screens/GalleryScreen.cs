using eQuantic.Samples;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// The gallery's wall (#1561): every panel of <see cref="Tilework"/>, a link to its own page. Opening one is a client
/// navigation, and the picture flies from the wall to the page that arrives, because both name it alike.
/// </summary>
[Page("/gallery", Title = "Gallery — eQuantic Console")]
public sealed class GalleryScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        return Column(gap: Space.S5, children: [
            Column(gap: Space.S1, cross: CrossAlign.Start, children: [
                Text("The gallery", TypeRole.Heading, theme.TextPrimary, headingLevel: 1),
                Text("Open a panel, and its picture flies to the page that shows it. The browser's back button brings it home.",
                    TypeRole.BodyM, theme.TextSecondary),
            ]),
            Tilework.Wall(theme, (piece, card) => Link($"/gallery/{piece.Id}", card)),
        ]);
    }
}
