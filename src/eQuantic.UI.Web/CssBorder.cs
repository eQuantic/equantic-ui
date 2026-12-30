using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A <see cref="Primitives.Border"/> as CSS draws it (#712): an inside border the box keeps room for is CSS's own
/// <c>border</c>, one shorthand where its four sides are alike and the widths, styles and colours by side where they
/// differ, the start and the end logical where they differ so they mirror under <c>rtl</c> (#1568). A border aligned on
/// or outside the edge, or laid over the box, takes no room in CSS, so it is an <c>outline</c>, offset by minus the part
/// of it inside the edge, which follows the box's radius and stays square on a square box. The TypeScript twin is
/// <c>CssBorder</c> in lowering/borders.ts and writes the same strings.
/// </summary>
internal readonly record struct CssBorder(Border Border)
{
    /// <summary>Whether CSS draws it with an outline.</summary>
    internal bool IsOutline => !Border.IsNone && (Border.Overlay || Border.Align != BorderAlign.Inside);

    /// <summary>The widths CSS's border takes: each side's where it is one, none where it is an outline.</summary>
    internal ResolvedInsets Widths => IsOutline
        ? default
        : new ResolvedInsets(Border.Start.Width, Border.Top.Width, Border.End.Width, Border.Bottom.Width);

    /// <summary>The room the border keeps that CSS's border does not take, which the box's padding is written with.</summary>
    internal ResolvedInsets Kept => KeptBeside(Widths);

    /// <summary>The room the border keeps, less <paramref name="widths"/> that CSS's border takes of it: what goes to the
    /// padding, and what comes out of it where the widths are a state's wider ones.</summary>
    internal ResolvedInsets KeptBeside(ResolvedInsets widths)
    {
        var room = Border.Room;
        return new ResolvedInsets(
            room.Start - widths.Start, room.Top - widths.Top, room.End - widths.End, room.Bottom - widths.Bottom);
    }

    /// <summary>The declarations that draw it, none where it draws nothing.</summary>
    internal IEnumerable<(string Property, string Value)> Declarations()
    {
        if (Border.IsNone) yield break;
        var start = Border.Start;
        if (IsOutline)
        {
            yield return ("outline", Line(start));
            yield return ("outline-offset", TokenCss.Px(Border.Align switch
            {
                BorderAlign.Center => -start.Width / 2,
                BorderAlign.Outside => 0,
                _ => -start.Width,
            }));
            yield break;
        }
        if (Border.IsUniform)
        {
            yield return ("border", Line(start));
            yield break;
        }
        var (top, end, bottom) = (Border.Top, Border.End, Border.Bottom);
        foreach (var declaration in Wide(Widths, collapse: false)) yield return declaration;
        // A side of no width draws no line and no colour, so it takes the first drawn side's: where the drawn sides
        // agree, one value says all four.
        var drawn = !start.IsNone ? start : !top.IsNone ? top : !end.IsNone ? end : bottom;
        BorderSide Or(BorderSide side) => side.IsNone ? drawn : side;
        foreach (var declaration in BySide("style", Style(Or(start).Line), Style(Or(top).Line), Style(Or(end).Line),
                     Style(Or(bottom).Line), collapse: true))
            yield return declaration;
        foreach (var declaration in BySide("color", TokenCss.Value(Or(start).Color), TokenCss.Value(Or(top).Color),
                     TokenCss.Value(Or(end).Color), TokenCss.Value(Or(bottom).Color), collapse: true))
            yield return declaration;
    }

    /// <summary>
    /// The colour declarations of a border on its way to <paramref name="to"/>'s colours, each side's colour mixed by
    /// <paramref name="mix"/> from its own: what a collapsed look blends, which has this border's widths, lines and place
    /// (<see cref="BoxStyle.Collapsed"/>). The outline's colour where it is one.
    /// </summary>
    internal IEnumerable<(string Property, string Value)> Blending(Border to, Func<string, string, string> mix)
    {
        if (Border.IsNone) yield break;
        var (start, top, end, bottom) = (Border.Start, Border.Top, Border.End, Border.Bottom);
        string Mixed(BorderSide from, BorderSide target) => mix(TokenCss.Value(target.Color), TokenCss.Value(from.Color));
        if (IsOutline)
        {
            yield return ("outline-color", Mixed(start, to.Start));
            yield break;
        }
        var first = !start.IsNone ? Mixed(start, to.Start) : !top.IsNone ? Mixed(top, to.Top)
            : !end.IsNone ? Mixed(end, to.End) : Mixed(bottom, to.Bottom);
        string Side(BorderSide from, BorderSide target) => from.IsNone ? first : Mixed(from, target);
        foreach (var declaration in BySide("color", Side(start, to.Start), Side(top, to.Top), Side(end, to.End),
                     Side(bottom, to.Bottom), collapse: true))
            yield return declaration;
    }

    /// <summary>The width declarations of the four sides alone, one value for the four where they agree and
    /// <paramref name="collapse"/> asks for it.</summary>
    internal static IEnumerable<(string Property, string Value)> Wide(ResolvedInsets widths, bool collapse) => BySide("width",
        TokenCss.Px(widths.Start), TokenCss.Px(widths.Top), TokenCss.Px(widths.End), TokenCss.Px(widths.Bottom), collapse);

    /// <summary>The CSS word of a line.</summary>
    internal static string Style(BorderLine line) =>
        line switch { BorderLine.Dashed => "dashed", BorderLine.Dotted => "dotted", _ => "solid" };

    private static string Line(BorderSide side) =>
        $"{TokenCss.Px(side.Width)} {Style(side.Line)} {TokenCss.Value(side.Color)}";

    /// <summary>
    /// One property of the four sides: <c>border-*</c> with CSS's top, right, bottom and left where the start and the end
    /// agree, and <c>border-block-*</c> and <c>border-inline-*</c>, which mirror under <c>rtl</c>, where they differ.
    /// </summary>
    private static IEnumerable<(string Property, string Value)> BySide(string member, string start, string top,
        string end, string bottom, bool collapse)
    {
        if (start != end)
        {
            yield return ($"border-block-{member}", TokenCss.Pair(top, bottom));
            yield return ($"border-inline-{member}", TokenCss.Pair(start, end));
            yield break;
        }
        yield return ($"border-{member}", collapse && top == start && bottom == start
            ? start
            : $"{top} {end} {bottom} {start}");
    }
}
