using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads one rung of a table of its slot, under a thumb and small, and no other leaf of it.</summary>
internal sealed class ReadsOneRung : StatelessComponent
{
    public ReadsOneRung(string title, LookProbeSlot? style = null)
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
        return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Rungs?.Comfortable?.Small ?? 6) }, new Text(Title));
    }
}
