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
            Section(theme, "Fluent’s input", "One rounded border with a darker bottom, at rest, hovered and pressed.",
                new Box(new BoxStyle(), BorderScenes.FluentInput()) { Bookmark = "border-fluent-input" }),
            Section(theme, "Material’s outlined field", "Drawn over the field, so a thicker outline on focus moves nothing.",
                new Box(new BoxStyle(), BorderScenes.MaterialOutlinedField()) { Bookmark = "border-material-field" }),
            Section(theme, "Dashed and dotted", "A file drop area’s dashes, and dashes and dots around a radius.",
                new Box(new BoxStyle(), BorderScenes.DashedAndDotted()) { Bookmark = "border-dashes" }),
            Section(theme, "Accents", "A bar down one side, and a rule under a header on a rounded card.",
                new Box(new BoxStyle(), BorderScenes.Accents()) { Bookmark = "border-accents" }),
            Section(theme, "A hover that widens the border", "The content stands still: the wider border is drawn over "
                + "the padding.",
                new Box(new BoxStyle
                {
                    Padding = EdgeInsets.All(4),
                    Border = new Border(1, theme.TextPrimary),
                    Hover = new StyleDiff { Border = new Border(3, theme.TextPrimary) },
                },
                new Box(new BoxStyle { Width = 40, Height = 20, Background = theme.TextSecondary }) { Bookmark = "border-hover-content" })
                {
                    Bookmark = "border-hover",
                }),
            Section(theme, "A focus ring under a press", "A box with no room draws a state's border inside its edge, "
                + "and a second state's shadow leaves it there.",
                new Box(new BoxStyle(), BorderScenes.FocusUnderPress()) { Bookmark = "border-focus-press" }),
            Section(theme, "A box inside a box", "Each draws its own hover's border.",
                new Box(new BoxStyle(), BorderScenes.Nested()) { Bookmark = "border-nested" }),
            Section(theme, "A border that glides", "The side arrives, and the box's own inner shadow stays.",
                new Box(new BoxStyle(), BorderScenes.Glide()) { Bookmark = "border-glide" }),
            Section(theme, "A gap for a child on the side", "The top side is left undrawn along the child that sits on "
                + "it, as an outlined field's label asks, and the ground shows through.",
                new Box(new BoxStyle(), BorderScenes.Cutout()) { Bookmark = "border-cutout" }),
            Section(theme, "The same, the child at the end", "The gap follows the child.",
                new Box(new BoxStyle(), BorderScenes.Cutout(124)) { Bookmark = "border-cutout-end" }),
            Section(theme, "The same, right to left", "The start is the right: the child, and its gap, are mirrored.",
                new Box(new BoxStyle(), Directionality(TextDirection.RightToLeft, BorderScenes.Cutout()))
                {
                    Bookmark = "border-cutout-rtl",
                }),
            Section(theme, "A gap below, and in a centred border", "The bottom side makes way too, and a border that "
                + "stands on the edge is cut where the child is.",
                new Box(new BoxStyle(), BorderScenes.CutoutBottomAndCentred()) { Bookmark = "border-cutout-bottom" }),
            Section(theme, "A gap in sides of their own", "Four different sides, and a box with no top side around a "
                + "child across both edges.",
                new Box(new BoxStyle(), BorderScenes.CutoutSides()) { Bookmark = "border-cutout-sides" }),
            Section(theme, "A raised child of a cut box", "A border drawn over its box holds nothing in it, and one drawn "
                + "inside the edge holds the box’s content under what follows.",
                new Box(new BoxStyle(), BorderScenes.CutoutUnderARaisedChild()) { Bookmark = "border-cutout-raised" }),
            Section(theme, "A gap that collapses", "Its colour follows the header’s scroll, as a plain border’s does.",
                new Box(new BoxStyle(), Row(gap: Space.S4, children: [
                    new Box(BorderScenes.Collapsing(cutout: false)) { Bookmark = "border-collapsing-plain" },
                    new Box(BorderScenes.Collapsing(cutout: true),
                        BorderCutout(Text("Label", TypeRole.Caption, theme.TextPrimary))) { Bookmark = "border-collapsing-cut" },
                ]))
                {
                    Bookmark = "border-cutout-collapsing",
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
