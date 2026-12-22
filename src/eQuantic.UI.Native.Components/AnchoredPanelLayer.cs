using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// An open anchored panel, as the hit regions see it (#989): the box <paramref name="Bounds"/> it is laid out in on screen,
/// the position <paramref name="Panel"/> it is built at, and where its layer's hit regions end, <paramref name="AfterHit"/>.
/// A press inside the box is the panel's, as on the web, where the panel is an element that takes the press and the pointer
/// where no control of it does: a hint's text, or a list's padding, whose press would otherwise reach what the panel stands
/// over, a sheet's cell that points a reference into the formula. A control of the panel is a hit region registered at a
/// position built under <paramref name="Panel"/>, and a region registered after <paramref name="AfterHit"/> stands over it.
/// The cursor, text, link, code and sheet regions registered before <paramref name="From"/> are what the panel covers: a
/// field, a link, a code surface or a sheet of the panel's own is registered from it on, and takes the press and the
/// pointer where it is, with or without a scrim, as the web's element does. <paramref name="Row"/> is the row the keyboard
/// is on in a list, which the host brings into view (#2696).
/// </summary>
internal readonly record struct AnchoredPanelLayer(Rect Bounds, Element Panel, int AfterHit, RegionMark From,
    PanelRow? Row = null);
