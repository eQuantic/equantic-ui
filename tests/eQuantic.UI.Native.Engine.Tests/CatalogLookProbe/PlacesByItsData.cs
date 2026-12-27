using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that sizes a bar by each value it is given, and draws each bar at an opacity of its own: the size is what the data decides, layout and no look, and the opacity is a look.</summary>
internal sealed class PlacesByItsData : StatelessComponent
{
    public PlacesByItsData(IReadOnlyList<double> values, LookProbeSlot? style = null)
    {
        Values = values;
        Style = style;
    }

    public IReadOnlyList<double> Values { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = Style ?? theme.Values.Get<LookProbeSlot>();
        var column = new Column(gap: slot?.Gap ?? 8);
        foreach (var value in Values)
            column.Add(new Box(new BoxStyle { Height = SizeValue.Fixed((float)(value * 10)), Opacity = 0.5f }));
        return column;
    }
}
