using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A padding as CSS writes it, side by side: <c>padding</c> with CSS's top, right, bottom and left where the start and the
/// end agree, so it reads the same in both directions and the classes of a symmetric padding never move, and
/// <c>padding-block</c> and <c>padding-inline</c>, which mirror under <c>rtl</c>, where they differ (#1568). The TypeScript
/// twin is <c>paddingDeclarations</c> in css-distances.ts.
/// </summary>
internal readonly record struct CssPadding(string Start, string Top, string End, string Bottom)
{
    /// <summary><paramref name="own"/> and the dp <paramref name="more"/> adds to each side, or takes from it: a number of
    /// dp is summed here, and a step of the scale keeps its variable, whose dp only the cascade knows.</summary>
    internal static CssPadding Of(EdgeInsets own, ResolvedInsets more = default) => new(
        TokenCss.SpaceShifted(own.Start, more.Start), TokenCss.SpaceShifted(own.Top, more.Top),
        TokenCss.SpaceShifted(own.End, more.End), TokenCss.SpaceShifted(own.Bottom, more.Bottom));

    /// <summary>The physical shorthand, null where the start and the end differ.</summary>
    internal string? Shorthand => Start == End ? $"{Top} {End} {Bottom} {Start}" : null;

    /// <summary>The top and the bottom where the start and the end differ, null otherwise.</summary>
    internal string? Block => Start == End ? null : TokenCss.Pair(Top, Bottom);

    /// <summary>The start and the end where they differ, null otherwise.</summary>
    internal string? Inline => Start == End ? null : TokenCss.Pair(Start, End);

    /// <summary>The declarations that write it.</summary>
    internal IEnumerable<(string Property, string Value)> Declarations()
    {
        if (Shorthand is { } padding) yield return ("padding", padding);
        if (Block is { } block) yield return ("padding-block", block);
        if (Inline is { } inline) yield return ("padding-inline", inline);
    }
}
