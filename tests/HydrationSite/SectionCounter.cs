using eQuantic.UI.Primitives;

namespace HydrationSite;

/// <summary>A component of a section that draws itself again alone: its text names no colour, so it is the section's ink
/// before the press and after it.</summary>
public sealed class SectionCounter : StatefulComponent
{
    private int _count;

    public override VisualNode Build(ComponentContext context) =>
        Pressable(Text($"pressed {_count}", TypeRole.BodyM), () => SetState(() => _count++));
}
