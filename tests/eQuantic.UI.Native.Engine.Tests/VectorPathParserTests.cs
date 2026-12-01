using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>W4 icons: the pure-C# SVG path parser — the ONE normalizer every platform rasterizer
/// consumes. Everything lowers to moves/lines/cubics/closes.</summary>
public class VectorPathParserTests
{
    [Fact]
    public void AbsoluteMoveLine_Close_ParsesToVerbs()
    {
        var segments = VectorPath.Parse("M4 3h5v7L4 10z");

        segments.Should().HaveCount(5);
        segments[0].Verb.Should().Be(VectorVerb.Move);
        segments[1].Verb.Should().Be(VectorVerb.Line);
        segments[1].End.X.Should().Be(9);   // h5 is relative-horizontal
        segments[1].End.Y.Should().Be(3);
        segments[2].End.Y.Should().Be(10);  // v7
        segments[4].Verb.Should().Be(VectorVerb.Close);
    }

    [Fact]
    public void CompactNumbers_AndNegatives_Lex()
    {
        var segments = VectorPath.Parse("M1.5.5l-1-1");

        segments[0].End.X.Should().Be(1.5f);
        segments[0].End.Y.Should().Be(0.5f);
        segments[1].End.X.Should().Be(0.5f);
        segments[1].End.Y.Should().Be(-0.5f);
    }

    [Fact]
    public void Quadratic_ElevatesToCubic()
    {
        var segments = VectorPath.Parse("M0 0Q3 0 3 3");

        segments[1].Verb.Should().Be(VectorVerb.Cubic);
        segments[1].C1.X.Should().BeApproximately(2f, 0.001f);   // 0 + 2/3·(3−0)
        segments[1].C2.Y.Should().BeApproximately(1f, 0.001f);   // 3 + 2/3·(0−3)
        segments[1].End.X.Should().Be(3);
    }

    [Fact]
    public void Arc_ConvertsToCubics_EndingExactly()
    {
        // Half circle radius 5: land exactly on the endpoint, split into ≤90° cubics.
        var segments = VectorPath.Parse("M0 0a5 5 0 0 1 10 0");

        segments.Should().HaveCountGreaterThan(2);
        segments[^1].Verb.Should().Be(VectorVerb.Cubic);
        segments[^1].End.X.Should().BeApproximately(10, 0.001f);
        segments[^1].End.Y.Should().BeApproximately(0, 0.001f);
    }

    /// <summary>
    /// A half circle is two quarter turns, so two cubics, on every host. Its sweep comes from <c>acos(-1)</c>, which
    /// is π to within an ulp that differs between libms: Apple's answers <c>0x40490FDA</c>, glibc's and Windows'
    /// <c>0x40490FDB</c>. Split by the ceiling of the sweep over a quarter turn, the half circle was three cubics on
    /// macOS and two elsewhere, two different circles, and Cura's tiles drew up to 4/255 apart over the slabs' dark
    /// grounds on Linux and Windows against the goldens recorded on a Mac.
    /// </summary>
    [Theory]
    [InlineData("M-26.658 0A26.658 26.658 0 1 0 26.658 0A26.658 26.658 0 1 0 -26.658 0Z", 2)]
    [InlineData("M23.8735 29A5.1265 5.1265 0 1 0 34.1265 29A5.1265 5.1265 0 1 0 23.8735 29Z", 2)]
    [InlineData("M0 0a5 5 0 0 1 10 0", 2)]
    [InlineData("M0 0a5 5 0 1 1 10 0", 2)]
    [InlineData("M0 0a5 5 0 0 0 5 5", 1)]
    public void AWholeNumberOfQuarterTurns_IsThatManyCubics_OnEveryHost(string data, int cubicsPerArc)
    {
        var segments = VectorPath.Parse(data);
        var arcs = data.Count(c => c is 'A' or 'a');

        segments.Count(segment => segment.Verb == VectorVerb.Cubic).Should().Be(arcs * cubicsPerArc,
            "a sweep of a whole number of quarter turns is that many cubics, whichever ulp acos(-1) answers");
    }

    [Fact]
    public void CuratedGlyphs_AllParse()
    {
        foreach (Primitives.Icons glyph in Enum.GetValues<Primitives.Icons>())
        {
            var resolved = Primitives.CuratedIcons.Resolve(glyph);
            VectorPath.Parse(resolved.Path).Should().NotBeEmpty(
                $"the curated '{resolved.Name}' glyph must lower to drawable segments");
        }
    }

    [Fact]
    public void ImplicitLineAfterMove_AndMalformedTail_KeepParsed()
    {
        var segments = VectorPath.Parse("M0 0 5 5 Xnope");

        segments.Should().HaveCount(2, "M's extra pairs are implicit lines; junk stops the parse");
        segments[1].Verb.Should().Be(VectorVerb.Line);
        segments[1].End.X.Should().Be(5);
    }
}
