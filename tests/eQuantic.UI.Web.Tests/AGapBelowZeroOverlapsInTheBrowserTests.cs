using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A flex's gap below zero in a browser (#814): CSS takes no negative <c>gap</c>, so the realizer writes it as a start
/// margin, and the boxes land where Photon puts them (<c>AGapBelowZeroOverlapsOnPhotonTests</c>), mirrored right to
/// left.
/// </summary>
public class AGapBelowZeroOverlapsInTheBrowserTests
{
    private sealed record Drawn(float X, float Y, float Width, float Height);

    private static Box Bordered(SizeValue width) => new(new BoxStyle
    {
        Width = width,
        Height = 40,
        Border = new Border(1, ColorToken.Constant(Color.FromRgb(0, 0, 0))),
    });

    private static Row Three(Func<VisualNode> child, SizeValue width, bool wrap = false, float? runGap = null)
    {
        var row = new Row(gap: -1) { Width = width, Wrap = wrap, RunGap = runGap };
        for (var i = 0; i < 3; i++) row.Add(child());
        return row;
    }

    /// <summary>The row's own box, then every child box the row lowers to, in order.</summary>
    private static (Drawn Row, Drawn[] Boxes) Draw(string chrome, Row row, bool rightToLeft = false)
    {
        var page = new Column(gap: 0) { Cross = CrossAlign.Start, Width = 600 };
        page.Add(row);
        var sink = new StyleSink();
        var lowered = HtmlRenderer.RenderNode(WebRealizer.Lower(page, PhotonTheme.Instance, TypeScale.None, sink).Render());
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(PhotonTheme.Instance) + sink.Css
            + "</style><body style=\"margin:0\" dir=\"" + (rightToLeft ? "rtl" : "ltr") + "\">" + lowered
            + "<pre id=out></pre><script>const row=document.body.firstElementChild.firstElementChild;"
            + "const box=e=>{const r=e.getBoundingClientRect();const o=row.getBoundingClientRect();"
            + "return {X:r.x-(e===row?0:o.x),Y:r.y-(e===row?0:o.y),Width:r.width,Height:r.height}};"
            + "const leaves=[...row.querySelectorAll('.eq-box')].filter(e=>getComputedStyle(e).borderTopWidth==='1px');"
            + "document.getElementById('out').textContent='RESULT'+JSON.stringify([box(row),...leaves.map(box)])+'END';</script>";
        var drawn = JsonSerializer.Deserialize<Drawn[]>(HeadlessChrome.Reported(chrome, html))!;
        return (drawn[0], drawn[1..]);
    }

    [SkippableTheory]
    [InlineData(false, 0, 99, 198)]
    [InlineData(true, 198, 99, 0)]
    public void ThreeBoxes_ShareTheirEdges(bool rightToLeft, float first, float second, float third)
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var (row, boxes) = Draw(chrome!, Three(() => Bordered(100), SizeValue.Hug), rightToLeft);

        row.Width.Should().Be(298);
        boxes.Select(box => box.X).Should().Equal(first, second, third);
    }

    [SkippableFact]
    public void ChildrenThatShareTheWidth_AreEachTheirShareOfItAndTheOverlaps()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var (_, boxes) = Draw(chrome!, Three(() => new Flexible(Bordered(SizeValue.Fill), 1), 298));

        boxes.Select(box => (box.X, box.Width)).Should().Equal((0, 100), (99, 100), (198, 100));
    }

    [SkippableFact]
    public void AWrappedLine_OverlapsWithinItself_AndStartsWhereTheFirstDid()
    {
        var chrome = HeadlessChrome.Path;
        Skip.If(chrome is null, "No Chrome on this host.");

        var (row, boxes) = Draw(chrome!, Three(() => Bordered(100), 250, wrap: true, runGap: 0));

        boxes.Select(box => (box.X, box.Y)).Should().Equal((0, 0), (99, 0), (0, 40));
        row.Height.Should().Be(80);
    }
}
