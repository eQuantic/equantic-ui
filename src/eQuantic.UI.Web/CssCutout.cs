using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A border of a box that states a cutout, at rest or in a state, as the web writes it (#3011): CSS has no border with a
/// gap, so the box draws none of its own, keeps the border's room as padding, and states the line's values as custom
/// properties, from which the pieces of the shell's sheet draw it around the marked child. Its widths, lines and colours
/// by side, how far outside the box it reaches, its corners, and whether it has the gap. The TypeScript twin is
/// <c>cutoutDeclarations</c> in lowering/cutout.ts and writes the same strings.
/// </summary>
internal readonly record struct CssCutout(Border Border, CornerRadii Corners)
{
    /// <summary>The padding a box of <paramref name="own"/> padding writes: its own, and the room the border keeps.</summary>
    internal EdgeInsets Padding(EdgeInsets own)
    {
        var room = Border.Room;
        return new EdgeInsets(own.Start + room.Start, own.Top + room.Top, own.End + room.End, own.Bottom + room.Bottom);
    }

    /// <summary>A length the sheet's rules compute with: always with its unit, since <c>calc(-1 * 0)</c> is a number and
    /// the property that reads it is then dropped.</summary>
    internal static string Length(float dp) => dp == 0 ? "0px" : TokenCss.Px(dp);

    /// <summary>Whether the box draws a line inside its edge, at rest or in a state: under its content, as CSS paints a
    /// border, so the box holds its content in itself.</summary>
    internal static bool HoldsALineUnder(in BoxStyle style) =>
        IsUnder(style.Border) || IsUnder(style.Hover?.Border) || IsUnder(style.Focus?.Border)
        || IsUnder(style.Pressed?.Border) || IsUnder(style.Scrolled?.Border) || IsUnder(style.Populated?.Border);

    private static bool IsUnder(Border? border) => border is { IsNone: false, Overlay: false, Align: BorderAlign.Inside };

    /// <summary>The custom properties that draw it.</summary>
    internal IEnumerable<(string Property, string Value)> Declarations()
    {
        var (start, top, end, bottom) = (Border.Start, Border.Top, Border.End, Border.Bottom);
        // A side of no width draws no line and no colour, so it takes a drawn side's, and a pair says one value.
        var drawn = !start.IsNone ? start : !top.IsNone ? top : !end.IsNone ? end : bottom;
        BorderSide Or(BorderSide side) => side.IsNone ? drawn : side;
        yield return ("--eq-cut-t", Length(top.Width));
        yield return ("--eq-cut-b", Length(bottom.Width));
        yield return ("--eq-cut-s", Length(start.Width));
        yield return ("--eq-cut-e", Length(end.Width));
        yield return ("--eq-cut-yb", TokenCss.Pair(CssBorder.Style(Or(top).Line), CssBorder.Style(Or(bottom).Line)));
        yield return ("--eq-cut-yi", TokenCss.Pair(CssBorder.Style(Or(start).Line), CssBorder.Style(Or(end).Line)));
        yield return ("--eq-cut-cb", TokenCss.Pair(TokenCss.Value(Or(top).Color), TokenCss.Value(Or(bottom).Color)));
        yield return ("--eq-cut-ci", TokenCss.Pair(TokenCss.Value(Or(start).Color), TokenCss.Value(Or(end).Color)));
        // How far the line reaches outside the box, centred on its edge or outside it: four sides alike, as it is built.
        var outside = Border.Overlay ? 0 : Border.Align switch
        {
            BorderAlign.Outside => top.Width,
            BorderAlign.Center => top.Width / 2,
            _ => 0f,
        };
        yield return ("--eq-cut-o", Length(outside));
        float Grown(float radius) => radius > 0 ? radius + outside : 0;
        var radii = new CornerRadii(Grown(Corners.TopLeft), Grown(Corners.TopRight),
            Grown(Corners.BottomRight), Grown(Corners.BottomLeft));
        yield return ("--eq-cut-r", TokenCss.Radius(radii));
        yield return ("--eq-cut-x", Length(Math.Max(Math.Max(radii.TopLeft, radii.TopRight),
            Math.Max(radii.BottomRight, radii.BottomLeft))));
        // One drawn inside the box's edge is under its content; any other is over it, as an outline.
        yield return ("--eq-cut-z", IsUnder(Border) ? "-1" : "auto");
        yield return ("--eq-cut-p", Border.Cutout ? "1" : "0");
    }
}
