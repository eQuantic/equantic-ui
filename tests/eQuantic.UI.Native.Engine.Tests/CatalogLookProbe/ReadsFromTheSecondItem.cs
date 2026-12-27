using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads a member of its slot only between two items: with one item it draws none, with three the first, the middle and the last each differ. A member read so is no dead member.</summary>
internal sealed class ReadsFromTheSecondItem : StatelessComponent
{
    public ReadsFromTheSecondItem(IReadOnlyList<string> items, LookProbeSlot? style = null)
    {
        Items = items;
        Style = style;
    }

    public IReadOnlyList<string> Items { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var slot = Style ?? theme.Values.Get<LookProbeSlot>();
        var column = new Column(gap: slot?.Gap ?? 8);
        for (var index = 0; index < Items.Count; index++)
        {
            if (index > 0) column.Add(new Box(new BoxStyle { Background = slot?.SeparatorColor ?? theme.Border, Height = SizeValue.Fixed(1) }));
            column.Add(new Text(Items[index]));
        }
        return column;
    }
}
