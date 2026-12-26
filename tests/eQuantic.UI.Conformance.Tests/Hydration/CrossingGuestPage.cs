using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that builds a component whose parameter has the name of one its base does not keep.</summary>
[Page("/crossing-guest")]
public sealed class CrossingGuestPage : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) => new CrossingGuest("ada");
}
