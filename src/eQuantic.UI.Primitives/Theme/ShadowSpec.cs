namespace eQuantic.UI.Primitives;

/// <summary>
/// One shadow of a box, as its author states it (#2482): its offset on both axes, its blur, its spread, its colour and
/// whether it is inside the box. A box and an elevation level hold a LIST of them, the first on top. The numbers mean the
/// same on every target, and they are the CSS specification's, the language every design system's values are written in:
/// <list type="bullet">
/// <item><see cref="OffsetX"/> casts to the right of the screen and <see cref="OffsetY"/> down. They are physical: a light
/// does not mirror with the reading direction, so a component that stands on the other side picks the other shadow.</item>
/// <item><see cref="Blur"/> is a Gaussian whose standard deviation is half of it, and zero is a sharp edge. A negative
/// blur is refused where the list is written.</item>
/// <item><see cref="Spread"/> moves the shape's straight edges outward for an outer shadow and inward for an inner one, and
/// its corners by the same amount. A corner tighter than a spread that grows it takes the spread times
/// <c>1 + (r - 1)³</c>, <c>r</c> being the corner's radius over the spread, so a square corner stays square.</item>
/// <item>An outer shadow has the shape of the box and is painted outside the box alone, under its fill.</item>
/// <item>An <see cref="Inner"/> shadow has the shape of the box inside its border (the padding box) and is painted inside it
/// alone, over the fill and under the border.</item>
/// </list>
/// A shadow whose two offsets, blur and spread are all zero draws nothing.
/// </summary>
public readonly record struct ShadowSpec(float OffsetX, float OffsetY, float Blur, float Spread, ColorToken Color)
{
    /// <summary>Whether the shadow is inside the box rather than cast outside it: the designers' and SwiftUI's word for what
    /// CSS calls <c>inset</c>.</summary>
    public bool Inner { get; init; }

    /// <summary>Whether it has no offset, no blur and no spread, so there is nothing to draw.</summary>
    public bool IsNone => OffsetX == 0 && OffsetY == 0 && Blur == 0 && Spread == 0;

    /// <summary><paramref name="shadows"/> as it was written, after refusing what no target could draw alike: a blur below
    /// zero, or one that is not a number, makes a browser drop the whole list where Photon would draw the rest.</summary>
    internal static IReadOnlyList<ShadowSpec>? Drawable(IReadOnlyList<ShadowSpec>? shadows, string member)
    {
        if (shadows is null) return null;
        for (var i = 0; i < shadows.Count; i++)
            if (!(shadows[i].Blur >= 0))
                throw new ArgumentOutOfRangeException(member, "A shadow's blur is zero or more.");
        return shadows;
    }
}
