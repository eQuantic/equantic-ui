using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>Where files may be dropped (#1216): registered where it was drawn, for the host to answer by.</summary>
internal sealed partial class EmitVisitor
{
    private void EmitDropTarget(DropTarget node, EmitState s)
    {
        if (s.Node.Element is { } at) s.Input.Add(new DropRegion(s.Node.Bounds, s.Node.Bounds, at, node));
        Descend(s);
    }
}
