using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A panel the overlay pass drew over the page, as the hit regions see it: an open anchored panel (#989), or what a code
/// surface or a sheet offers and explains (#1024). It is the box <paramref name="Bounds"/> it is drawn in on screen,
/// the position <paramref name="Panel"/> it is built at, and where its layer's hit regions end, <paramref name="AfterHit"/>.
/// A press inside the box is the panel's, as on the web, where the panel is an element that takes the press and the pointer
/// where no control of it does: a hint's text, or a list's padding, whose press would otherwise reach what the panel stands
/// over, a sheet's cell that points a reference into the formula. A control of the panel is a hit region registered at a
/// position built under <paramref name="Panel"/>, and a region registered after <paramref name="AfterHit"/> stands over it.
/// The cursor, text, link, code and sheet regions registered before <paramref name="From"/> are what the panel covers: a
/// field, a link, a code surface or a sheet of the panel's own is registered from it on, and takes the press and the
/// pointer where it is, with or without a scrim, as the web's element does.
/// </summary>
/// <param name="Bounds">The box on screen the panel is drawn in.</param>
/// <param name="Panel">The position the panel is built at.</param>
/// <param name="AfterHit">Where the hit regions of its layer end.</param>
/// <param name="From">Where the other regions of its layer begin.</param>
/// <param name="Surface">The position of the code surface or the sheet whose list or note the panel is, null for an
/// anchored node's: the pointer over it is still over that surface, so a card being read stays open.</param>
/// <param name="Inverse">From the screen back to the space the panel was laid out in, where a transform draws it: a
/// turned list is tested against its own shape, or the corners of the box around it took the presses aimed at the code
/// drawn there (#690). Null where none does.</param>
/// <param name="Local">The panel's box in that space.</param>
/// <param name="Row">The row the keyboard is on in an anchored list, which the host brings into view (#2696).</param>
internal readonly record struct PanelLayer(Rect Bounds, Element Panel, int AfterHit, RegionMark From,
    Element? Surface = null, Matrix2D? Inverse = null, Rect Local = default, PanelRow? Row = null)
{
    /// <summary>Whether <paramref name="point"/>, on screen, lands on the panel.</summary>
    public bool Contains(Point point) =>
        Bounds.Contains(point) && (Inverse is not { } back || Local.Contains(back.Transform(point)));
}
