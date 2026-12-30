using eQuantic.UI.Primitives;

namespace HydrationSite.Pages;

/// <summary>The step <see cref="InViewPage"/> adds: a component, whose key is on what it builds.</summary>
public sealed class InViewStep : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) =>
        Box(new BoxStyle { Height = 400 }, Text("The next step", TypeRole.Heading));
}
