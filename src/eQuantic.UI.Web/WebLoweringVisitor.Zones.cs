using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

internal sealed partial class WebLoweringVisitor
{
    /// <summary>
    /// An area items are carried over (#2117, TS twin: <c>lowerDropZone</c>): no element of its own, its CHILD marked as
    /// the zone the runtime's zone controller finds by <c>data-eq-zone</c> (the group), with its id and its steps. The
    /// controller's reports are custom events the client dispatches; the server declares them and runs none, so the
    /// parity net notices the client losing one.
    /// </summary>
    private HtmlElement? LowerDropZone(DropZone zone, bool? horizontalAxis)
    {
        if (Lower(zone.Child, horizontalAxis, LoweringPath.Child) is not RealizedElement child) return null;
        child.RawAttributes ??= new Dictionary<string, string>();
        child.RawAttributes["data-eq-zone"] = zone.Group;
        child.RawAttributes["data-eq-zone-id"] = zone.Id;
        // The app's steps, which the controller snaps a place to and the keyboard moves by. An axis without one writes
        // nothing. TS twin: lowerDropZone.
        if (zone.Step.Width > 0) child.RawAttributes["data-eq-zone-step-x"] = TokenCss.Number(zone.Step.Width);
        if (zone.Step.Height > 0) child.RawAttributes["data-eq-zone-step-y"] = TokenCss.Number(zone.Step.Height);
        if (zone.Label.Length > 0)
        {
            child.RawAttributes["data-eq-zone-label"] = zone.Label;
            // A named zone is a labelled group to a reader, unless what it marks already says what it is.
            if (child.Role is null && !child.RawAttributes.ContainsKey("role"))
            {
                child.Role = "group";
                child.AriaLabel ??= zone.Label;
            }
        }
        if (!zone.Enabled) child.RawAttributes["data-eq-zone-off"] = "1";
        // The words a reader hears while the keyboard carries an item, which the controller reads from the zone the
        // item was picked up from. A zone with none says nothing.
        if (zone.Announcements is { } words)
        {
            child.RawAttributes["data-eq-zone-say-instructions"] = words.Instructions;
            child.RawAttributes["data-eq-zone-say-picked-up"] = words.PickedUp;
            child.RawAttributes["data-eq-zone-say-moved"] = words.Moved;
            child.RawAttributes["data-eq-zone-say-refused"] = words.Refused;
            child.RawAttributes["data-eq-zone-say-dropped"] = words.Dropped;
            child.RawAttributes["data-eq-zone-say-put-back"] = words.PutBack;
        }
        child.CustomEvents["eq-zone-dropped"] = ClientDispatches;
        if (zone.OnHovered is not null) child.CustomEvents["eq-zone-hovered"] = ClientDispatches;
        if (zone.Accepts is not null) child.CustomEvents["eq-zone-accepts"] = ClientDispatches;
        if (zone.Describes is not null) child.CustomEvents["eq-zone-describes"] = ClientDispatches;
        return child;
    }

    /// <summary>
    /// One item a pointer or the keyboard carries over a zone (#2117, TS twin: <c>lowerDragItem</c>): its child marked
    /// with the item's id, and a target for the pointer, which a transparent layer above it would otherwise take away
    /// (`none` inherits), as a sortable item declares itself.
    /// </summary>
    private HtmlElement? LowerDragItem(DragItem item, bool? horizontalAxis)
    {
        if (Lower(item.Child, horizontalAxis, LoweringPath.Child) is not RealizedElement child) return null;
        child.Style ??= new HtmlStyle();
        child.Style.PointerEvents = "auto";
        child.RawAttributes ??= new Dictionary<string, string>();
        child.RawAttributes["data-eq-zone-item"] = item.Id;
        if (item.Name is { Length: > 0 } name) child.RawAttributes["data-eq-zone-name"] = name;
        if (!item.Enabled) child.RawAttributes["data-eq-zone-item-off"] = "1";
        // The keyboard carries an item from its focus: one that takes none of its own (a box, not a button or a link)
        // becomes a Tab stop. The TS twin decides by the same tags.
        else if (child.TabIndex is null && child.Tag is not ("button" or "a" or "input" or "select" or "textarea"))
            child.TabIndex = 0;
        return child;
    }
}
