using eQuantic.UI.Material;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// The section <see cref="CrossingMaterialPage"/> draws in a theme it seeds itself (#2464): every role of the theme
/// above it, written as the record prints them, and a box filled with its inverse surface.
/// </summary>
public sealed class CrossingMaterialSection : StatelessComponent
{
    public override VisualNode Build(ComponentContext context)
    {
        var roles = context.Theme.Value<MaterialColorRoles>();
        var section = new Column();
        section.Add(new Text(roles.ToString(), TypeRole.BodyM));
        section.Add(new Box(new BoxStyle { Background = roles.InverseSurface }, new Text("section", TypeRole.BodyM)));
        return section;
    }
}
