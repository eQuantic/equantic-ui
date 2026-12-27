using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component whose SHAPE depends on a slot value: it wraps its line in a padded box, and draws the bare line when the slot says no padding. Both draw a look of their own (an opacity), and a moved theme that removes the wrapper has moved the wrapper's existence, not what it carries.</summary>
internal sealed class ChangesShapeWithItsSlot : StatelessComponent
{
    public ChangesShapeWithItsSlot(string title, LookProbeSlot? style = null)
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
        var line = new Box(new BoxStyle { Height = SizeValue.Fixed(1), Opacity = 0.5f });
        if (gap == 0) return line;
        return new Box(new BoxStyle { Padding = EdgeInsets.All(gap), Opacity = 0.7f }, line);
    }
}
