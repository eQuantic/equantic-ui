using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads one member of its slot in one variant alone, the outline: a member the census finds in the cell that draws it, which is no dead member.</summary>
internal sealed class ReadsInOneVariantOnly : StatelessComponent
{
    public ReadsInOneVariantOnly(Variant variant, LookProbeSlot? style = null)
    {
        Variant = variant;
        Style = style;
    }

    public Variant Variant { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = Style ?? theme.Values.Get<LookProbeSlot>();
        return new Box(new BoxStyle
        {
            Border = new Border(Variant == Variant.Outline ? slot?.OutlineWidth ?? 1f : 0f, default),
            Padding = EdgeInsets.All(slot?.Gap ?? 8),
        });
    }
}
