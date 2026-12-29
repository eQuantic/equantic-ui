using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that draws the difference of two members of its slot: moved together to one value, they undo each other.</summary>
internal sealed class TakesOneFromAnother : StatelessComponent
{
    public TakesOneFromAnother(string title, LookProbeSlot? style = null)
    {
        Title = title;
        Style = style;
    }

    public string Title { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var slot = Style ?? context.Theme.Values.Get<LookProbeSlot>();
        return new Box(new BoxStyle { Padding = EdgeInsets.All(1000 + (slot?.Added ?? 0) - (slot?.TakenOff ?? 0)) }, new Text(Title));
    }
}
