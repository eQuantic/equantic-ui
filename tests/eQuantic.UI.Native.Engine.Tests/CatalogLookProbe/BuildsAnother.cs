using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that builds another component of the catalog, which writes a border and a role of its own: the entries are the inner component's, and the outer has none for them.</summary>
internal sealed class BuildsAnother : StatelessComponent
{
    public BuildsAnother(string title, LookProbeSlot? style = null)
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
        return new Column(gap: slot?.Gap ?? 8) { new WritesBesideItsSlot(Title) };
    }
}
