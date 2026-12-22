using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that clamps a member of its slot to a floor: the first value the census moves the member to changes nothing here, a later one does.</summary>
internal sealed class ClampsItsSlot : StatelessComponent
{
    public ClampsItsSlot(string title, LookProbeSlot? style = null)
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
        return new Box(new BoxStyle { Padding = EdgeInsets.All(MathF.Max(slot?.Clamped ?? 5, 20)) }, new Text(Title));
    }
}
