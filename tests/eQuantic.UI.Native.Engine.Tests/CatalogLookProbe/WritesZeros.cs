using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that writes a zero: an opacity, a member that can be unset, so a zero on it was written, and a border width, a member that cannot, so a zero on it says nothing.</summary>
internal sealed class WritesZeros : StatelessComponent
{
    public WritesZeros(string title, LookProbeSlot? style = null)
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
        return new Box(new BoxStyle { Opacity = 0f, Border = new Border(0f, default), Padding = EdgeInsets.All(slot?.Gap ?? 8) }, new Text(Title));
    }
}
