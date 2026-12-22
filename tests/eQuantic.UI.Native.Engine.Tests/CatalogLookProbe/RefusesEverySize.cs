using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that adds half a point to a member of its slot before it hands it to an <see cref="Icon"/>: the icon refuses every value the census moves the member to, and the member can be neither moved nor called dead.</summary>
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
        return new Icon(Icons.Check, (slot?.StrictSize ?? 23.5f) + 0.5f, theme.TextMuted);
    }
}
