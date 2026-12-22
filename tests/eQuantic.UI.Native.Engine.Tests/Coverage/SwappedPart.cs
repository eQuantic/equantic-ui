using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.Coverage;

/// <summary>A part of the style stage that a test swaps for another between frames, as a rebuild would: the shape
/// a transition glides from one to the other on (#2527).</summary>
internal sealed class SwappedPart(VisualNode first) : StatefulComponent
{
    private VisualNode _current = first;

    public void SwapTo(VisualNode next) => SetState(() => _current = next);

    public override VisualNode Build(ComponentContext context) => _current;
}
