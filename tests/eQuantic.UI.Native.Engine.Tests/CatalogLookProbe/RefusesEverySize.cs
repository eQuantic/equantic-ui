using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that adds half a point to a member of its slot before it hands it to an <see cref="Icon"/>, and holds
/// itself to four sizes of it: it refuses every value the census moves the member to, and the member can be neither moved
/// nor called dead.</summary>
internal sealed class RefusesEverySize : StatelessComponent
{
    public RefusesEverySize(string title, LookProbeSlot? style = null)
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
        var size = (slot?.StrictSize ?? 23.5f) + 0.5f;
        if (size is not (IconSize.Sm or IconSize.Dense or IconSize.Md or IconSize.Lg))
            throw new ArgumentOutOfRangeException(nameof(Style), size, "This component draws an icon of four sizes.");
        return new Icon(Icons.Check, size, theme.TextMuted);
    }
}
