using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web;

/// <summary>
/// A border that states a cutout (#3011): the box claims the <see cref="BorderCutout"/> under it, draws its line by the
/// pieces the shell's sheet places by that mark's anchor, and refuses to stand with none. The TypeScript twin is
/// lowering/cutout.ts.
/// </summary>
internal sealed partial class WebLoweringVisitor
{
    /// <summary>The class of a box whose border states a cutout; the mark's is <see cref="CutoutMark"/>, and each
    /// piece's is this one with its name.</summary>
    internal const string CutoutBox = "eq-cut";

    /// <summary>The class of a cut-out box that draws a line under its content, which it holds in itself.</summary>
    internal const string CutoutUnder = "eq-cut-under";

    /// <summary>The class of the <see cref="BorderCutout"/> a box claims.</summary>
    internal const string CutoutMark = "eq-cut-mark";

    /// <summary>The box above whose border states a cutout, or null outside every one: a layer starts with none.</summary>
    private CutoutClaim? _cutout;

    public HtmlElement? Visit(BorderCutout mark, bool? horizontalAxis) => LowerCutoutMark(mark);

    private HtmlElement LowerCutoutMark(BorderCutout mark)
    {
        var host = LowerPart(mark);
        if (_cutout is { } claim)
        {
            host.ClassName = string.IsNullOrEmpty(host.ClassName) ? CutoutMark : $"{CutoutMark} {host.ClassName}";
            claim.Claimed = true;
            claim.Padding = mark.Padding;
        }
        return host;
    }

    /// <summary>Gives a claiming box its pieces, the class the sheet places them by and the gap's padding.</summary>
    private void MakeWay(RealizedElement element, CutoutClaim claim, bool holdsALineUnder)
    {
        if (!claim.Claimed) throw NothingToMakeWayFor();
        element.ClassName = holdsALineUnder
            ? $"{element.ClassName} {CutoutBox} {CutoutUnder}"
            : $"{element.ClassName} {CutoutBox}";
        element.Style!.Position ??= Position.Relative;
        Declare(element.Style, "--eq-cut-pad", CssCutout.Length(claim.Padding));
        foreach (var piece in CutoutPieces()) element.Children.Add(piece);
    }

    /// <summary>The five pieces that draw a cut-out box's line, each holding its own copy of it but the first.</summary>
    private static IEnumerable<HtmlElement> CutoutPieces()
    {
        yield return new RealizedElement("i") { ClassName = $"{CutoutBox}-rest" };
        foreach (var piece in new[] { "start", "end", "top", "bottom" })
        {
            var window = new RealizedElement("i") { ClassName = $"{CutoutBox}-{piece}" };
            window.Children.Add(new RealizedElement("i"));
            yield return window;
        }
    }

    /// <summary>Refuses a box that states a cutout and claimed none.</summary>
    private static InvalidOperationException NothingToMakeWayFor() => new(
        "A border states Border.Cutout and its box holds no BorderCutout to make way for: wrap the child that sits on "
        + "the border in BorderCutout, or leave Cutout false.");
}
