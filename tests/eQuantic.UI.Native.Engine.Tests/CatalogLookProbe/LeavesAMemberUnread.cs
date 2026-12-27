using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads one member of its slot, so the record's others (and <see cref="LookProbeSlot.Dead"/>, which no component reads) move nothing here.</summary>
internal sealed class LeavesAMemberUnread : StatelessComponent
{
    public LeavesAMemberUnread(string title, LookProbeSlot? style = null)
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
        return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Gap ?? 8) }, new Text(Title));
    }
}
