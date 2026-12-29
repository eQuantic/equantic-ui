using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that writes a type role of its own, where its slot has a member for it: the look the census exists to name. It writes a border too, so a component that builds it has something to be attributed.</summary>
internal sealed class WritesBesideItsSlot : StatelessComponent
{
    public WritesBesideItsSlot(string title, LookProbeSlot? style = null)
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
        return new Box(new BoxStyle { Border = new Border(1, default) }, new Text(Title, TypeRole.Caption));
    }
}
