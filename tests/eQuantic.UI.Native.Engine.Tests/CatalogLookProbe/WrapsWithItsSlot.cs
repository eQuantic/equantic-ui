using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads a size from its slot and draws the node it sizes in a box only where the slot states
/// something other than what the probe theme states, as a part with a look of its own does (#2602): the node is the same
/// node inside the box, so its size is moved by the slot.</summary>
internal sealed class WrapsWithItsSlot : StatelessComponent
{
    public WrapsWithItsSlot(string title, LookProbeSlot? style = null)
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
        var gap = slot?.Gap ?? 8;
        var line = new Box(new BoxStyle { Height = SizeValue.Fixed(gap) });
        return new Row { gap == 8 ? line : new Box(new BoxStyle(), line) };
    }
}
