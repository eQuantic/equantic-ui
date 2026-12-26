using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A card that leaves its content to the class below it.</summary>
public abstract class CrossingCardBase : StatelessComponent
{
    public override VisualNode Build(ComponentContext context) => Body();

    protected abstract VisualNode Body();
}
