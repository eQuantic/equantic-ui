using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A border of a box that states a cutout, at rest or in a state, as the web writes it (#3011): CSS has no border with a
/// gap, so the box draws none of its own, keeps the border's room as padding, and states the line as custom properties,
/// from which the pieces of the shell's sheet draw it around the marked child. Its widths, lines and colours by side, how
/// far outside the box it reaches and whether it has the gap; the corners are the box's, written apart, since a state
/// changes either alone. The TypeScript twin is <c>cutoutDeclarations</c> in lowering/cutout.ts and writes the same
/// strings.
/// </summary>
internal readonly record struct CssCutout(Border Border)
{
    /// <summary>What a piece of the line glides, each with the family of the box's channels that times it.</summary>
    private static readonly (StyleChannels Channel, string Property)[] Glided =
    [
        (StyleChannels.Colors, "border-color"),
        (StyleChannels.Size, "border-width"),
        (StyleChannels.Corners, "border-radius"),
    ];

    /// <summary>The pieces' own <c>transition</c>, which the box states for them since each channel of it has a motion of its
    /// own (#2728), without what its collapsed look moves (#1558), which follows the scroll. Nothing where nothing of the
    /// line glides, and the sheet's <c>none</c> stands.</summary>
    internal static IEnumerable<(string Property, string Value)> Glide(GlideTimings glides, IReadOnlySet<string>? moved)
    {
        if (TokenCss.TransitionList(glides, Glided, moved) is { } list) yield return ("--eq-cut-glide", list);
    }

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

    /// <summary>The custom properties that draw the line.</summary>
    internal IEnumerable<(string Property, string Value)> Declarations()
    {
        var (start, top, end, bottom) = Sides(Border);
        yield return ("--eq-cut-t", Length(Border.Top.Width));
        yield return ("--eq-cut-b", Length(Border.Bottom.Width));
        yield return ("--eq-cut-s", Length(Border.Start.Width));
        yield return ("--eq-cut-e", Length(Border.End.Width));
        yield return ("--eq-cut-yb", TokenCss.Pair(CssBorder.Style(top.Line), CssBorder.Style(bottom.Line)));
        yield return ("--eq-cut-yi", TokenCss.Pair(CssBorder.Style(start.Line), CssBorder.Style(end.Line)));
        yield return ("--eq-cut-cb", TokenCss.Pair(TokenCss.Value(top.Color), TokenCss.Value(bottom.Color)));
        yield return ("--eq-cut-ci", TokenCss.Pair(TokenCss.Value(start.Color), TokenCss.Value(end.Color)));
        // How far the line reaches outside the box, centred on its edge or outside it: four sides alike, as it is built.
        var outside = Border.Overlay ? 0 : Border.Align switch
        {
            BorderAlign.Outside => Border.Top.Width,
            BorderAlign.Center => Border.Top.Width / 2,
            _ => 0f,
        };
        yield return ("--eq-cut-o", Length(outside));
        // One drawn inside the box's edge is under its content; any other is over it, as an outline.
        yield return ("--eq-cut-z", IsUnder(Border) ? "-1" : "auto");
        yield return ("--eq-cut-p", Border.Cutout ? "1" : "0");
    }

    /// <summary>The line's colours on their way to <paramref name="to"/>'s, blended by <paramref name="mix"/> where the
    /// pieces read them (#1558).</summary>
    internal IEnumerable<(string Property, string Value)> Blending(Border to, Func<string, string, string> mix)
    {
        if (Border.IsNone) yield break;
        var (start, top, end, bottom) = Sides(Border);
        var target = Sides(to);
        string Mixed(BorderSide from, BorderSide towards) => mix(TokenCss.Value(towards.Color), TokenCss.Value(from.Color));
        yield return ("--eq-cut-cb", TokenCss.Pair(Mixed(top, target.Top), Mixed(bottom, target.Bottom)));
        yield return ("--eq-cut-ci", TokenCss.Pair(Mixed(start, target.Start), Mixed(end, target.End)));
    }

    /// <summary>The line's corners, from the radii the box draws.</summary>
    internal static IEnumerable<(string Property, string Value)> Corners(CornerRadii corners) =>
        Corners(Grown(corners.TopStart), Grown(corners.TopEnd), Grown(corners.BottomEnd), Grown(corners.BottomStart));

    /// <summary>The line's corners on their way from the box's radii to <paramref name="to"/>, each as
    /// <paramref name="blend"/> writes it.</summary>
    internal static IEnumerable<(string Property, string Value)> Corners(CornerRadii from, CornerRadii to,
        Func<float, float, string> blend)
    {
        string Blended(float start, float end)
        {
            if (start == end) return Grown(end);
            var radius = blend(start, end);
            // A corner that is square at one end stays square there.
            var reach = start > 0 && end > 0 ? "var(--eq-cut-o)" : $"sign({radius}) * var(--eq-cut-o)";
            return $"calc({radius} + {reach})";
        }
        return Corners(Blended(from.TopStart, to.TopStart), Blended(from.TopEnd, to.TopEnd),
            Blended(from.BottomEnd, to.BottomEnd), Blended(from.BottomStart, to.BottomStart));
    }

    /// <summary>A round corner grown by how far the line reaches outside the box, which is the active border's, so it is
    /// read from <c>--eq-cut-o</c> where the line is drawn; a square one stays square.</summary>
    private static string Grown(float radius) =>
        radius > 0 ? $"calc({TokenCss.Px(radius)} + var(--eq-cut-o))" : "0px";

    /// <summary>The corners as the pieces round them, read by the direction where one differs from the one across, as the
    /// box's own are (#814), and the largest of them, which is the same in both.</summary>
    private static IEnumerable<(string Property, string Value)> Corners(string topStart, string topEnd,
        string bottomEnd, string bottomStart)
    {
        var alike = topStart == topEnd && topEnd == bottomEnd && bottomEnd == bottomStart;
        yield return ("--eq-cut-r", TokenCss.CornerList(topStart, topEnd, bottomEnd, bottomStart));
        yield return ("--eq-cut-x", alike ? topStart : $"max({topStart}, {topEnd}, {bottomEnd}, {bottomStart})");
    }

    /// <summary>The four sides as they are written: one of no width draws no line and no colour, so it takes a drawn
    /// side's, and a pair says one value.</summary>
    private static (BorderSide Start, BorderSide Top, BorderSide End, BorderSide Bottom) Sides(Border border)
    {
        var (start, top, end, bottom) = border;
        var drawn = !start.IsNone ? start : !top.IsNone ? top : !end.IsNone ? end : bottom;
        BorderSide Or(BorderSide side) => side.IsNone ? drawn : side;
        return (Or(start), Or(top), Or(end), Or(bottom));
    }
}
