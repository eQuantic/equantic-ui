using eQuantic.UI.Material;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page of an app on Material (#2464): it fills a box with the role Material publishes and the vocabulary does not
/// name, <see cref="MaterialColorRoles.InverseSurface"/>, read from the theme the app serves, and draws a section in a
/// Material theme it seeds itself, whose roles it writes out. <see cref="ThemeValuesCrossingTests"/> renders it on the
/// server and builds its twin, with Material's sources compiled for the browser as an app's build compiles a package
/// that carries them.
/// </summary>
[Page("/crossing-material")]
public sealed class CrossingMaterialPage : StatelessComponent
{
    /// <summary>The seed of the section the page builds itself, another than the app's.</summary>
    public static readonly Color SectionSeed = Color.FromRgb(0xB3, 0x26, 0x1E);

    public override VisualNode Build(ComponentContext context)
    {
        var roles = context.Theme.Value<MaterialColorRoles>();
        var page = new Column();
        page.Add(new Box(new BoxStyle { Background = roles.InverseSurface }, new Text("inverse", TypeRole.BodyM)));
        page.Add(new Theme(MaterialTheme.FromSeed(SectionSeed), new CrossingMaterialSection()));
        return page;
    }
}
