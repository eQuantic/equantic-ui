using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.CatalogLookProbe;

/// <summary>A component that reads a member of its slot only when it has a title AND an integer it may go without is at its default: the plain form has no title, and the filled one raises the integer. A member read so is no dead member.</summary>
internal sealed class ReadsAtAnIntegersDefault : StatelessComponent
{
    public ReadsAtAnIntegersDefault(string? title = null, int lines = 1, LookProbeSlot? style = null)
    {
        Title = title;
        Lines = lines;
        Style = style;
    }

    public string? Title { get; }

    public int Lines { get; }

    public LookProbeSlot? Style { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var slot = Style ?? context.Theme.Values.Get<LookProbeSlot>();
        if (Title is null) return new Box(new BoxStyle { Padding = EdgeInsets.All(slot?.Gap ?? 8) });
        return new Box(new BoxStyle { Padding = EdgeInsets.All(Lines == 1 ? slot?.OneLinePadding ?? 4 : slot?.Gap ?? 8) }, new Text(Title));
    }
}
