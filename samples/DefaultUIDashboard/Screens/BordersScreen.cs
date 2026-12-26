using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A box's borders (#712): each scene of <see cref="BorderScenes"/> at its own size and bookmarked, so
/// <c>scripts/check-cross-target-goldens.cs</c> photographs each by its id and compares it with the PNG Photon's
/// Reference backend drew from the same scene, and a box whose hover widens its border, which the browser suite reads.
/// <para>
/// A link on the desk leads here.
/// </para>
/// </summary>
[Page("/borders", Title = "Borders — eQuantic Console")]
public sealed class BordersScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        return Column(gap: Space.S6, cross: CrossAlign.Start, children: [
            Text("Borders", TypeRole.Heading, theme.TextPrimary),
            Text("A border is one value of four sides, each with its width, colour and line. Each scene below is drawn by "
                + "both targets.", TypeRole.BodyM, theme.TextSecondary),
            Section(theme, "One side on a rounded box", "A bottom side tapers around the corners it meets.",
                new Box(new BoxStyle(), BorderScenes.SideAlone()) { Bookmark = "border-side-alone" }),
            Section(theme, "A hover that widens the border", "The content stands still: the wider border is drawn over "
                + "the padding.",
                new Box(new BoxStyle
                {
                    Padding = EdgeInsets.All(4),
                    BorderWidth = 1,
                    BorderColor = theme.TextPrimary,
                    Hover = new StyleDiff { BorderWidth = 3 },
                },
                new Box(new BoxStyle { Width = 40, Height = 20, Background = theme.TextSecondary }) { Bookmark = "border-hover-content" })
                {
                    Bookmark = "border-hover",
                }),
        ]);
    }

    private static VisualNode Section(IAppTheme theme, string title, string note, VisualNode content) =>
        Column(gap: Space.S2, cross: CrossAlign.Start, children: [
            Text(title, TypeRole.Title, theme.TextPrimary),
            Text(note, TypeRole.Caption, theme.TextSecondary),
            content,
        ]);
}
