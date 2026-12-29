using eQuantic.UI.Native.Engine;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a code surface or a sheet offers and explains in this frame (its options, then its notes: the children after its
/// first), kept by the paint walk for the overlay pass (#1024). They are laid out with the surface, each at its place in
/// it, and drawn in the window's layer: past every edge that clips the surface, over the page, under a layer opened later.
/// </summary>
/// <param name="State">How the surface was being drawn: its node, the look and the theme around it, and the input's
/// transform and focus chain. Its clip is left behind.</param>
/// <param name="Place">Where on the device the surface's walk stood.</param>
/// <param name="Document">Where the surface stands among the focus stops, the shortcuts and the live regions, which
/// follow the document and not the paint, kept true until the pass comes to it.</param>
internal sealed record SurfaceOffers(EmitState State, DrawingPlace Place, OfferPlace Document);
