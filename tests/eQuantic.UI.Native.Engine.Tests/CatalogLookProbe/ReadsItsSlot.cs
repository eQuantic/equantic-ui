using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>The same text, with its role read from the slot and the SDK's own as the fallback, and a padding read the same way: nothing the census names, though the fallback IS the value the probe theme states.</summary>
internal sealed class ReadsItsSlot : StatelessComponent
{
    public ReadsItsSlot(string title, LookProbeSlot? style = null)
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
        return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Gap ?? 8) },
            new Text(Title, slot?.TitleRole ?? TypeRole.Caption));
    }
}
