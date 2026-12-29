using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Files a person carries over the window from the system's file manager and drops on a <see cref="DropTarget"/>
/// (#1216). A shell hands the host where the files are and, at the end, the files; the host answers which target
/// is under them, by the rules the browser's half (<c>dom/file-drop.ts</c>) keeps:
/// <list type="bullet">
/// <item>every target under the files is OVER them, an outer one around an inner one too, as a browser's enter
/// bubbles, and a disabled one as well: each hears <see cref="DropTarget.OnDragOverChanged"/> once each way;</item>
/// <item>the innermost target under the drop takes the files, and no target around it takes them again; a
/// disabled innermost target refuses them, and none around it takes them in its place.</item>
/// </list>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The targets files are carried over, by their positions, which stay the same from one frame to the
    /// next while their nodes are built again, with the node each last answered with.</summary>
    private readonly Dictionary<Element, DropTarget> _dropOver = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Files are carried over the window at <paramref name="point"/>, in dp. Every target under them is told it is
    /// over, and every target no longer under them that it is not. Answers whether the innermost target there takes
    /// files, which the shell shows the person as a copy rather than a refusal.
    /// </summary>
    public bool DragFilesOver(Point point)
    {
        var under = DropTargetsAt(point);
        var gone = _dropOver.Keys.Where(at => !under.Any(region => ReferenceEquals(region.Element, at))).ToList();
        foreach (var at in gone) Leave(at);
        foreach (var region in under)
        {
            if (_dropOver.ContainsKey(region.Element))
            {
                _dropOver[region.Element] = region.Node;
                continue;
            }
            _dropOver[region.Element] = region.Node;
            region.Node.OnDragOverChanged?.Invoke(true);
            NeedsRender = true;
        }
        return under.Count > 0 && under[^1].Node.Enabled;
    }

    /// <summary>The files left the window, or the drag was given up: no target is over them any more.</summary>
    public void DragFilesLeft()
    {
        foreach (var at in _dropOver.Keys.ToList()) Leave(at);
    }

    /// <summary>
    /// <paramref name="files"/> are dropped at <paramref name="point"/>, in dp. Every target over them hears they
    /// are not any more, and the innermost target under the point takes them if it is enabled. Answers whether one
    /// did; nothing is taken from an empty drop.
    /// </summary>
    public bool DropFiles(Point point, IReadOnlyList<PickedFile> files)
    {
        var under = DropTargetsAt(point);
        DragFilesLeft();
        if (under.Count == 0 || files.Count == 0) return false;
        var innermost = under[^1].Node;
        if (!innermost.Enabled) return false;
        innermost.OnDropped(files);
        NeedsRender = true;
        return true;
    }

    private void Leave(Element at)
    {
        if (!_dropOver.Remove(at, out var node)) return;
        node.OnDragOverChanged?.Invoke(false);
        NeedsRender = true;
    }

    /// <summary>The targets a press at <paramref name="point"/> would reach (#2834), outer first, as the tree holds them:
    /// one something else stands over there hears nothing of the files, as the browser sends the drag to what is in
    /// front.</summary>
    private List<DropRegion> DropTargetsAt(Point point)
    {
        var under = new List<DropRegion>();
        if (_lastFrame is not { DropRegions: { Count: > 0 } regions, PointerTargets: var targets }) return under;
        foreach (var index in HeardAt(targets, point))
        {
            if (!targets[index].Holder) continue;
            for (var i = 0; i < regions.Count; i++)
                if (ReferenceEquals(regions[i].Element, targets[index].Element)
                    && Covers(regions, i, regions[i].Visible, point)) under.Insert(0, regions[i]);
        }
        return under;
    }
}
