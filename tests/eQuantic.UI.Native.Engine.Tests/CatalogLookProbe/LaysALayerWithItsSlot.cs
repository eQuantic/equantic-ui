using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads a size from its slot and draws the node it sizes over a layer of its own only where the
/// slot states something other than what the probe theme states, as a field draws its row over an indicator (#815): the
/// node is the same node in the stack, so its size is moved by the slot.</summary>
internal sealed class LaysALayerWithItsSlot : StatelessComponent
{
    public LaysALayerWithItsSlot(string title, LookProbeSlot? style = null)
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
        if (gap == 8) return new Box(new BoxStyle(), line);
        var layers = new Stack();
        layers.Add(new Box(new BoxStyle()));
        layers.Add(line);
        return new Box(new BoxStyle(), layers);
    }
}
