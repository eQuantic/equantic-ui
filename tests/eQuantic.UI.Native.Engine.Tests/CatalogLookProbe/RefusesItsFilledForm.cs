using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that throws as soon as it is given something to show: the census can draw it plain and never filled, which it must say, since the looks of its filled form are ones it cannot see.</summary>
internal sealed class RefusesItsFilledForm : StatelessComponent
{
    public RefusesItsFilledForm(IReadOnlyList<string> items, LookProbeSlot? style = null)
    {
        Items = items;
        Style = style;
    }

    public IReadOnlyList<string> Items { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = Style ?? theme.Values.Get<LookProbeSlot>();
        if (Items.Count > 0) throw new InvalidOperationException("this component cannot be given items");
        return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Gap ?? 8) }, new Text("x", TypeRole.Label));
    }
}
