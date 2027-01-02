using eQuantic.UI.Native.Framework;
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
/// <param name="States">The states of the control the layer is a part of, whose boxes show them wherever they are drawn, as
/// the web's, whose layer is an element inside the control's host, do (#2602).</param>
/// <param name="Content">The look in effect where the node that queued the layer stands
/// (<see cref="EmitState.Content"/>, #1577): the layer is laid out and painted under it, so a panel
/// shown in a layer of its own looks as it would in place, where the web lowers it.</param>
/// <param name="Combo">What the layer's listbox says, when a text field it hangs from makes it an editable
/// combobox's, or null: the option the keyboard is on is said from that field as it changes (#1088).</param>
/// <param name="Panel">The anchored panel the layer holds, or null: the pass puts it where it has room in the window once
/// it is laid out (<see cref="AnchoredPanel"/>, #1933, #2696).</param>
/// <param name="FocusChain">The chain of <see cref="Focus"/> and <see cref="FocusScope"/> nodes the node that queued the
/// layer stands under (<see cref="InputSink.FocusChain"/>, #1897), zero for none: the layer stands in the focus tree where
/// its node does, as it stands in the element tree, so a menu opened from inside a modal layer is in the layer's walk.</param>
/// <param name="Offers">What a code surface or a sheet offers and explains, in place of a layer: laid out already, with the
/// surface, and only drawn by the pass (#1024). Null for a layer.</param>
/// <param name="Scrim">What the layer holds under its anchored panel, over the page: what hears a press outside the panel, which
/// an item that is carried goes through, or a veil that only dims the page, which everything does
/// (<see cref="PointerTargets.Scrim"/>, #2923). Null for any other layer.</param>
internal readonly record struct QueuedLayer(Overlay? Layer, NodeElement? Holder, bool InScrolledHeader,
    float? CollapseFraction, ControlScope States, ContentStyle? Content, ComboAnnouncement? Combo = null, AnchoredPanel? Panel = null,
    int FocusChain = 0, SurfaceOffers? Offers = null, VisualNode? Scrim = null);
