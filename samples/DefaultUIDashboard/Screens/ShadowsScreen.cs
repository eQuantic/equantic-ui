using eQuantic.Samples;
using eQuantic.UI.Primitives;

namespace eQuantic.Console;

/// <summary>
/// A box's shadows as design languages state them (#2482): each language's list, written from its values in
/// <see cref="ShadowScenes"/>, at the scene's own size and bookmarked, so <c>scripts/check-cross-target-goldens.cs</c>
/// photographs each by its id and compares it with the PNG Photon's Reference backend drew from the same scene.
/// <para>
/// A Polaris button whose hover adds an outer shadow ahead of its inner ones, which the browser suite reads halfway
/// through its transition, and a card at the theme's level 3.
/// </para>
/// <para>
/// A link on the desk leads here.
/// </para>
/// </summary>
[Page("/shadows", Title = "Shadows — eQuantic Console")]
public sealed class ShadowsScreen : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;

        return Column(gap: Space.S6, cross: CrossAlign.Start, children: [
            Text("Shadows", TypeRole.Heading, theme.TextPrimary),
            Text("A shadow states its offsets, blur, spread, colour and whether it falls inside the box, and a box takes a "
                + "list of them. Each scene below is one design language's own values.", TypeRole.BodyM, theme.TextSecondary),
            Section(theme, "The definition", "Two rings, the first on top, and a shadow cut under a box with no fill.",
                new Box(new BoxStyle(), ShadowScenes.Definition()) { Bookmark = "shadow-definition" }),
            Section(theme, "Polaris", "Its button at rest, and its primary button hovered.",
                new Box(new BoxStyle(), ShadowScenes.Polaris()) { Bookmark = "shadow-polaris" }),
            Section(theme, "Ant Design", "A drawer at the end of a window casts sideways.",
                new Box(new BoxStyle(), ShadowScenes.Drawer()) { Bookmark = "shadow-drawer" }),
            Section(theme, "Fluent 2", "shadow16, an ambient and a key layer.",
                new Box(new BoxStyle(), ShadowScenes.Fluent()) { Bookmark = "shadow-fluent" }),
            Section(theme, "Material 3", "Level 3, the ambient layer over the key one.",
                new Box(new BoxStyle(), ShadowScenes.Material()) { Bookmark = "shadow-material" }),
            Section(theme, "Cura", "A stamp: two rings inside the box.",
                new Box(new BoxStyle(), ShadowScenes.Stamp()) { Bookmark = "shadow-stamp" }),
            Section(theme, "A hover that adds a shadow", "Polaris's primary button: hovering it adds an outer layer ahead "
                + "of the inner ones, and the change glides.",
                new Box(new BoxStyle(), Pressable(
                    ShadowScenes.PolarisFace(ShadowScenes.PolarisPrimary, new ColorToken(Color.FromRgb(0x30, 0x30, 0x30)),
                        hover: new StyleDiff { Shadows = ShadowScenes.PolarisPrimaryHover },
                        transition: new TransitionSpec(StyleChannels.Shadow, 200)),
                    onPressed: () => { }, label: "Save"))
                {
                    Bookmark = "shadow-hover",
                }),
            Section(theme, "The theme's level 3", "A card at elevation 3, as the theme states that level.",
                new Box(new BoxStyle
                {
                    Width = 120,
                    Height = 80,
                    Background = theme.Surface,
                    CornerRadius = new CornerRadii(Radius.Md),
                    Elevation = 3,
                })
                {
                    Bookmark = "shadow-elevation",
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
