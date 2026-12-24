using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A layer the paint walk found, waiting for the realizer's overlay pass: the layer, and the
/// position whose deferred slot builds what it shows.
/// <para>
/// That position is the <see cref="Overlay"/>'s own, whose child is built only when the layer is
/// shown, or the <see cref="Anchored"/> node's, whose panel is shown inside a layer the paint walk
/// makes around it. Either way the pass shows the slot just before laying the layer out, and a layer
/// that is not shown in a frame takes what its slot held out of the tree when the frame ends.
/// </para>
/// </summary>
/// <param name="Layer">What the pass lays out against the viewport and paints above the page, or null for a surface's
/// <paramref name="Offers"/>.</param>
/// <param name="Holder">The position whose deferred slot holds the layer's content. Never null for
/// a node the layout measured; the pass refuses one that is.</param>
/// <param name="InScrolledHeader">Whether the layer was found inside a scrolled pinned header: its
/// boxes show their <c>Scrolled</c> diff, as the web's do, whose layer is an element inside the
/// header's (#1769).</param>
/// <param name="CollapseFraction">How far the nearest collapsing header the layer was found inside has collapsed, or null
/// where none is around it: the layer's boxes blend into their <c>Collapsed</c> look by it, as the web's, whose layer is an
/// element inside the header's, inherit its fraction (#1558).</param>
/// <param name="Content">The look in effect where the node that queued the layer stands
/// (<see cref="EmitState.Content"/>, #1577): the layer is laid out and painted under it, so a panel
/// shown in a layer of its own looks as it would in place, where the web lowers it.</param>
/// <param name="Combo">What the layer's listbox says, when a text field it hangs from makes it an editable
/// combobox's, or null: the option the keyboard is on is said from that field as it changes (#1088).</param>
/// <param name="KeptInside">The anchored panel the layer holds, or null: the pass moves it back inside the viewport,
/// <see cref="Anchored.ViewportInset"/> from its edges, once it is laid out (#1933). The panel itself, never the node
/// that places it, which for a centred placement is a row twice as wide as the anchor's centre.</param>
/// <param name="FocusChain">The chain of <see cref="Focus"/> and <see cref="FocusScope"/> nodes the node that queued the
/// layer stands under (<see cref="InputSink.FocusChain"/>, #1897), zero for none: the layer stands in the focus tree where
/// its node does, as it stands in the element tree, so a menu opened from inside a modal layer is in the layer's walk.</param>
/// <param name="Offers">What a code surface or a sheet offers and explains, in place of a layer: laid out already, with the
/// surface, and only drawn by the pass (#1024). Null for a layer.</param>
internal readonly record struct QueuedLayer(Overlay? Layer, NodeElement? Holder, bool InScrolledHeader,
    float? CollapseFraction, ContentStyle? Content, ComboAnnouncement? Combo = null, VisualNode? KeptInside = null,
    int FocusChain = 0, SurfaceOffers? Offers = null)
{
    /// <summary>The same entry, for a surface whose place in the document moved by <paramref name="returned"/>, the focus
    /// stops, shortcuts and live regions that went back to a place before it.</summary>
    public QueuedLayer After(InputSink.DocumentPlace returned) => Offers is not { } offers ? this : this with
    {
        Offers = offers with
        {
            Document = new InputSink.DocumentPlace(offers.Document.Stops + returned.Stops,
                offers.Document.Shortcuts + returned.Shortcuts, offers.Document.Lives + returned.Lives),
        },
    };
}
