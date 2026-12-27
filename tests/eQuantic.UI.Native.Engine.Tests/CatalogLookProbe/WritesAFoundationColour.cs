using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads colours of the foundation directly, one in a state's diff, and states anatomy: a fill, an alignment, a line limit. The census names the colours, and the anatomy it does not.</summary>
internal sealed class WritesAFoundationColour : StatelessComponent
{
    public WritesAFoundationColour(string title, LookProbeSlot? style = null)
    {
        Title = title;
        Style = style;
    }

    public string Title { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = Style ?? theme.Values.Get<LookProbeSlot>();
        var row = new Row(gap: slot?.Gap ?? 8) { Cross = CrossAlign.Center, Width = SizeValue.Fill };
        row.Add(new Box(new BoxStyle
        {
            Foreground = theme.TextSecondary,
            Hover = new StyleDiff { Background = theme.SurfaceSubtle },
            Width = SizeValue.Fill,
            Clip = true,
        }, new Text(Title, maxLines: 2, align: TextAlignment.Center)));
        return row;
    }
}
