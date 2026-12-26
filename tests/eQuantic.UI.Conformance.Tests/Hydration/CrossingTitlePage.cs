using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that builds a component whose members share their names with its base's.</summary>
[Page("/crossing-title")]
public sealed class CrossingTitlePage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) => new CrossingTitle("ada", "x");
}
