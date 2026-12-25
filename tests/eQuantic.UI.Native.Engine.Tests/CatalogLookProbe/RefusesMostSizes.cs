using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that hands a member of its slot to an <see cref="Icon"/> and holds itself to four sizes of it, as a
/// component with a ladder of its own would: most values the census moves the member to are refused, which is no verdict
/// on the look of the icon beside it.</summary>
internal sealed class RefusesMostSizes : StatelessComponent
{
    public RefusesMostSizes(string title, LookProbeSlot? style = null)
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
        var size = slot?.IconSize ?? IconSize.Md;
        if (size is not (IconSize.Sm or IconSize.Dense or IconSize.Md or IconSize.Lg))
            throw new ArgumentOutOfRangeException(nameof(Style), size, "This component draws an icon of four sizes.");
        return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Gap ?? 8) }, new Icon(Icons.Check, size, theme.TextMuted));
    }
}
