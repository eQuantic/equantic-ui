using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A page that hands the component it builds other values once it changes.</summary>
[Page("/crossing-item")]
public sealed class CrossingItemPage : StatefulComponent
{
    private bool _isChanged;

    public void Change() => _isChanged = true;

    public override VisualNode Build(ComponentContext context) => _isChanged
        ? new CrossingItem("bob") { Rank = 3, Level = 4 }
        : new CrossingItem("ada") { Rank = 1, Level = 2 };
}
