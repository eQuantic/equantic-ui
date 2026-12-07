using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The areas items are carried over and their items (#2117): each registers where it was drawn, among the sortable
/// regions, for the host to lift an item, find the zone under the pointer and measure a place by, and an item the host
/// carries is dimmed in its place while a copy of it follows the pointer over the frame, as a sortable item's does
/// (<c>PhotonHost.Zones</c>).
/// </summary>
internal sealed partial class EmitVisitor
{
    private void EmitDropZone(DropZone node, EmitState s)
    {
        if (s.Node.Element is { } at)
        {
            s.Input.Add(new SortRegion(s.Node.Bounds, s.Node.Bounds, at, node, s.Node));
            // What the keyboard's carry last said in this zone's words is a polite live region's text, recorded here
            // because this walk runs once a frame, as a sortable list's is.
            if (NodeStates.Find<LiveRegionState>(at) is { Words: { } words })
                s.Input.Add(new LiveRegionMark(at, "", LiveRegionUrgency.Polite, s.Node, words));
        }
        Descend(s);
    }

    private void EmitDragItem(DragItem node, EmitState s)
    {
        if (s.Node.Element is not { } at)
        {
            Descend(s);
            return;
        }
        s.Input.Add(new SortRegion(s.Node.Bounds, s.Node.Bounds, at, node, s.Node));
        if (NodeStates.Find<SortLiftState>(at) is not { Lifted: true } lift)
        {
            Descend(s);
            return;
        }
        if (lift is { Follows: true, Copy: null }) RecordCopy(lift, s);
        s.Builder.PushLayer(lift.LiftedOpacity);
        Descend(s);
        s.Builder.PopLayer();
    }
}
