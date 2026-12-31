using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A space takes its advance by every measurer this machine hosts, unless a wrap falls on it. A rich text asks for the gap
/// between two of its words as a lone space, and a field's caret stands after the text before it, which may end in one.
/// DirectWrite's service measured both as nothing, so on Windows a rich text drew its words one against the other, and the
/// caret stood still until the letter after the space (#@@SPACE@@).
/// </summary>
public class ASpaceTakesItsAdvanceTests
{
    private static readonly TypeStyle Style = PhotonTheme.Instance.Type(TypeRole.BodyM);

    /// <summary>Every measurer this machine hosts.</summary>
    public static TheoryData<string> Available => TruncationContractTests.Available;

    [Theory]
    [MemberData(nameof(Available))]
    public void WhereverItStandsInAParagraph(string name)
    {
        var measurer = TruncationContractTests.Named(name);
        float Line(string text, int maxLines = 0) =>
            measurer.Measure(text, Style, TypeScale.None, float.PositiveInfinity, maxLines).Lines[0].Width;

        var space = Line("n n") - Line("nn");

        space.Should().BeGreaterThan(1);
        Line(" ").Should().BeApproximately(space, 0.05f, "{0} is asked for the gap between two words so", name);
        Line("   ").Should().BeApproximately(3 * space, 0.05f);
        Line(" n").Should().BeApproximately(space + Line("n"), 0.05f, "a paragraph starts with it");
        Line("n ").Should().BeApproximately(Line("n") + space, 0.05f, "a paragraph ends with it");
        Line("n \nn").Should().BeApproximately(Line("n") + space, 0.05f, "a break ends the paragraph as the text's end does");
        Line("n \nn", maxLines: 1).Should().BeApproximately(Line("n") + space, 0.05f, "so does it on the last line allowed");
    }

    [Theory]
    [MemberData(nameof(Available))]
    public void SoARichTextIsAsWideAsItsPlainTwin(string name)
    {
        var context = new LayoutContext(PhotonTheme.Instance, TruncationContractTests.Named(name));
        float Width(Text text) => LayoutEngine.Layout(text, 4000, 300, context).Text!.Width;

        Width(new Text("", TypeRole.BodyM, spans: [new TextRun("one house, "), new TextRun("two men and "), new TextRun("a son")]))
            .Should().BeApproximately(Width(new Text("one house, two men and a son", TypeRole.BodyM)), 0.5f);
    }

    /// <summary>What a field reads its caret's place from: the raster of the text before it.</summary>
    [Fact]
    public void AndWhatIsDrawnIsAsWideAsWhatWasMeasured()
    {
        foreach (var (name, measurer, rasterizer) in TruncationContractTests.Rasterizers())
        {
            float Drawn(string text)
            {
                var raster = rasterizer.Rasterize(text, Style, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;
                return (raster.Width - raster.PadRight) / 2f;
            }

            var measured = measurer.Measure("n ", Style, TypeScale.None, float.PositiveInfinity, 1).Width;

            Drawn("n ").Should().BeApproximately(measured, 0.51f, "{0} draws the line it measured", name);
            Drawn("n ").Should().BeGreaterThan(Drawn("n") + 1, "{0}'s caret moves with the space", name);
        }
    }
}
