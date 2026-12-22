using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component handed a node of the developer's, drawn inside a box whose padding it reads from the slot: the node keeps the role the developer gave it under any theme, and is no look of this component.</summary>
internal sealed class ShowsWhatItIsHanded : StatelessComponent
{
    public ShowsWhatItIsHanded(VisualNode child, LookProbeSlot? style = null)
    {
        Child = child;
        Style = style;
    }

    public VisualNode Child { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = Style ?? theme.Values.Get<LookProbeSlot>();
        return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Gap ?? 8) }, Child);
    }
}
