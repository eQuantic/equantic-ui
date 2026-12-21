using eQuantic.UI.Primitives;

namespace eQuantic.Samples;

/// <summary>
/// The brand the samples' theme carries (#2464), read as a member of the theme is: the display line in the brand's face
/// and ink on its wash, and a swatch of each colour. Switch the mode, or raise the system's contrast, and each colour
/// takes its own leg, as the theme's own colours do.
/// <para>
/// Written once: the dashboard transpiles this file for its <c>/colors</c> page and the desktop sample compiles the same
/// file for its layout section, so both targets read one record and draw one tree. The boxes are bookmarked
/// (<c>brand-ink</c>, <c>brand-wash</c>, <c>brand-display</c>) for whoever measures them.
/// </para>
/// </summary>
public sealed class BrandSpecimen : StatelessComponent
{
    /// <summary>The display line, set in the brand's own type style.</summary>
    public const string DisplayLine = "Settled today";

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var brand = theme.Value<BrandInks>();

        return Column(gap: Space.S3, cross: CrossAlign.Start, children: [
            new Box(new BoxStyle
            {
                Padding = EdgeInsets.Symmetric(Space.S5, Space.S4),
                Background = brand.Wash,
                CornerRadius = new CornerRadii(Radius.Md),
            }, Text(DisplayLine, color: brand.Ink, styleOverride: brand.Display))
            {
                Bookmark = "brand-display",
            },
            Row(gap: Space.S4, cross: CrossAlign.Center, children: [
                Swatch(theme, brand.Ink, "Ink", "brand-ink"),
                Swatch(theme, brand.Wash, "Wash", "brand-wash"),
            ]),
        ]);
    }

    private static VisualNode Swatch(IAppTheme theme, ColorToken color, string label, string bookmark) =>
        Row(gap: Space.S2, cross: CrossAlign.Center, children: [
            new Box(new BoxStyle
            {
                Width = 44,
                Height = 44,
                Background = color,
                BorderWidth = 1,
                BorderColor = theme.Border,
                CornerRadius = new CornerRadii(Radius.Md),
            }) { Bookmark = bookmark },
            Text(label, TypeRole.BodyM, theme.TextPrimary),
        ]);
}
