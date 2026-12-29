using System.Text.Json;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The segmented control in a browser (#814), laid out where Photon lays it (<c>ASegmentedControlOnPhotonTests</c>):
/// what it does when its segments do not fit, the lip about its thumb, and Material's joined segments and mark, left to
/// right and right to left.
/// </summary>
public class ASegmentedControlInTheBrowserTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    private static readonly string[] Ranges = ["Day", "Week", "Month"];

    private static readonly string[] Filters =
        ["Todos · 7", "Por verificar · 7", "Em verificação · 0", "Verificado · 0", "Não elegível · 0"];

    private static IAppTheme Wrapping => Photon.With(segmented: new SegmentedTheme { Overflow = SegmentedOverflow.Wrap });

    /// <summary>A segment's box, whether its label is cut, how its corners are drawn and its mark, if any.</summary>
    private sealed record Segment(float X, float Y, float Width, float Height, bool Cut, string Corners, float Mark,
        float LabelX, float LabelRight, float MarkX);

    private sealed record Drawn(float TrackHeight, Segment[] Segments);

    private static Drawn Draw(string chrome, IAppTheme theme, VisualNode control, bool rightToLeft = false)
    {
        var page = new Column(gap: 0) { Width = 390 };
        page.Add(control);
        var sink = new StyleSink();
        var lowered = HtmlRenderer.RenderNode(WebRealizer.Lower(page, theme, TypeScale.None, sink).Render());
        var html = "<!doctype html><meta charset=utf-8><style>" + ThemeStylesheet.Generate(theme) + sink.Css
            + "</style><body style=\"margin:0\" dir=\"" + (rightToLeft ? "rtl" : "ltr") + "\">" + lowered
            + "<pre id=out></pre><script>"
            + "const radios=[...document.querySelectorAll('[role=radio]')];"
            // The segment's box is the radio's first element; its label the last element that holds text alone.
            + "const read=r=>{const box=r.firstElementChild;const b=box.getBoundingClientRect();"
            + "const text=[...box.querySelectorAll('*')].filter(e=>!e.children.length&&e.textContent.trim()).pop();"
            + "const t=text.getBoundingClientRect();const svg=box.querySelector('svg');"
            + "const mark=svg?svg.parentElement.getBoundingClientRect():null;const c=getComputedStyle(box);"
            + "return {X:b.x,Y:b.y,Width:b.width,Height:b.height,Cut:text.scrollWidth>text.clientWidth,"
            + "Corners:[c.borderTopLeftRadius,c.borderTopRightRadius,c.borderBottomRightRadius,c.borderBottomLeftRadius].join(' '),"
            + "Mark:mark?mark.width:0,LabelX:t.x,LabelRight:t.right,MarkX:svg?svg.getBoundingClientRect().x:0}};"
            + "const track=radios[0].closest('[role=radiogroup]');"
            + "const outer=(track.firstElementChild.getAttribute('role')?track:track.firstElementChild).getBoundingClientRect();"
            + "document.getElementById('out').textContent='RESULT'+JSON.stringify({TrackHeight:outer.height,Segments:radios.map(read)})+'END';</script>";
        return JsonSerializer.Deserialize<Drawn>(HeadlessChrome.Reported(chrome, html))!;
    }

    private static string? Chrome() => HeadlessChrome.Path;

    [SkippableFact]
    public void FiveFiltersOnAPhone_UnderWrap_AreWhole_OnMoreThanOneLine_InTheSameTrack()
    {
        Skip.If(Chrome() is null, "No Chrome on this host.");

        // The small size, as on Photon: at the default size three of the labels of 15 do not fit a line of 390.
        var drawn = Draw(Chrome()!, Wrapping, new SegmentedControl(Filters, 0, _ => { }, size: SizeVariant.Small));

        drawn.Segments.Should().OnlyContain(segment => !segment.Cut);
        // How many a line holds is the host's font: three and two on a Mac, two, two and one on the Linux runner.
        var lines = drawn.Segments.GroupBy(segment => segment.Y).ToList();
        lines.Should().HaveCountGreaterThan(1);
        drawn.TrackHeight.Should().BeApproximately(lines.Count * drawn.Segments[0].Height + 6, 0.1f);
        foreach (var line in lines)
        {
            line.First().X.Should().BeApproximately(3, 0.1f);
            (line.Last().X + line.Last().Width).Should().BeApproximately(387, 0.1f);
        }
    }

    [SkippableFact]
    public void FiveFiltersOnAPhone_Cut_AreOneLine_AndSomeEndInAnEllipsis()
    {
        Skip.If(Chrome() is null, "No Chrome on this host.");

        var drawn = Draw(Chrome()!, Photon, new SegmentedControl(Filters, 0, _ => { }));

        drawn.Segments.Select(segment => segment.Y).Distinct().Should().ContainSingle();
        drawn.Segments.Should().Contain(segment => segment.Cut);
    }

    [SkippableFact]
    public void AHuggingControlWiderThanWhatHoldsIt_IsCutWithinIt()
    {
        Skip.If(Chrome() is null, "No Chrome on this host.");

        var drawn = Draw(Chrome()!, Photon, new SegmentedControl(Filters, 0, _ => { }, stretch: false));

        (drawn.Segments[^1].X + drawn.Segments[^1].Width).Should().BeLessThanOrEqualTo(387.1f);
    }

    [SkippableFact]
    public void SegmentsThatFit_AreDrawnAlike_UnderEitherOverflow()
    {
        Skip.If(Chrome() is null, "No Chrome on this host.");

        (float, float, float, float)[] Of(IAppTheme theme) => Draw(Chrome()!, theme, new SegmentedControl(Ranges, 1, _ => { }))
            .Segments.Select(s => (s.X, s.Y, s.Width, s.Height)).ToArray();

        Of(Wrapping).Should().Equal(Of(Photon));
    }

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void MaterialsSegments_AreJoined_TheOuterCornersRound_AndTheChosenOneMarked(bool rightToLeft)
    {
        Skip.If(Chrome() is null, "No Chrome on this host.");

        var drawn = Draw(Chrome()!, MaterialTheme.Instance, new SegmentedControl(Ranges, 0, _ => { }), rightToLeft);

        var segments = drawn.Segments;
        segments.Should().OnlyContain(segment => segment.Height == 40);
        var across = segments.OrderBy(segment => segment.X).ToArray();
        across[1].X.Should().BeApproximately(across[0].X + across[0].Width - 1, 0.1f, "one line between two");
        across[2].X.Should().BeApproximately(across[1].X + across[1].Width - 1, 0.1f);
        segments[0].Corners.Should().Be(rightToLeft ? "0px 999px 999px 0px" : "999px 0px 0px 999px");
        segments[1].Corners.Should().Be("0px 0px 0px 0px");
        segments[2].Corners.Should().Be(rightToLeft ? "999px 0px 0px 999px" : "0px 999px 999px 0px");

        var chosen = segments[0];
        chosen.Mark.Should().BeApproximately(26, 0.1f, "the check of 18 and 8 to its label");
        segments[1].Mark.Should().Be(0);
        var gap = rightToLeft ? chosen.MarkX - chosen.LabelRight : chosen.LabelX - (chosen.MarkX + 18);
        gap.Should().BeApproximately(8, 0.5f);
    }
}
