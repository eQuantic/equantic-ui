using System.Globalization;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the server draws for an <see cref="AnimatedBuilder"/> (#1559): the child its builder answers for the value
/// the node appears at, inside a wrapper that draws no box, so the page arrives drawn and the browser adopts the
/// markup and moves on from there. The browser's first lowering writes the same markup
/// (<c>animated-builder.spec.ts</c> holds the other half), and a parent reads the node through what it built, as
/// Photon lays it out.
/// </summary>
public class AnimatedBuilderLoweringTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, Theme).Render();

    /// <summary>Every text a lowered tree holds, in order.</summary>
    private static IEnumerable<string> Texts(HtmlNode node) =>
        (node.Tag == "#text" ? [node.TextContent ?? ""] : Enumerable.Empty<string>())
        .Concat(node.Children.SelectMany(Texts));

    [Fact]
    public void TheServerDrawsTheChildBuiltForTheArrivalValue()
    {
        var built = new List<double>();
        var node = new AnimatedBuilder(1, value =>
        {
            built.Add(value);
            return new Text("at " + value.ToString(CultureInfo.InvariantCulture));
        }, from: 0);

        var wrapper = Render(node);

        Texts(wrapper).Should().Equal("at 0");
        built.Should().OnlyContain(value => value == 0, "the page arrives drawn at the value the node appears at");
    }

    [Fact]
    public void WithNoFrom_TheServerDrawsTheTarget()
    {
        var node = new AnimatedBuilder(0.4, value => new Text("at " + value.ToString(CultureInfo.InvariantCulture)));

        Texts(Render(node)).Should().Equal("at 0.4");
    }

    [Fact]
    public void TheChildStandsInAWrapperThatDrawsNoBox()
    {
        var wrapper = Render(new AnimatedBuilder(1, value => new Text("at " + value.ToString(CultureInfo.InvariantCulture)), from: 0));
        wrapper.Tag.Should().Be("div");
        wrapper.Attributes.GetValueOrDefault("style", "").Should().Be("display: contents");
        wrapper.Children.Should().ContainSingle();
    }

    [Fact]
    public void AParentReadsTheFillOfWhatTheNodeBuilt_NotAnEmptyWrapper()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new Pressable(
            new AnimatedBuilder(1, _ => new Box(new BoxStyle { Width = SizeValue.Fill, MaxWidth = 640 }, new Text("x")), from: 0),
            () => { }));

        var pressable = Render(row).Children.Should().ContainSingle().Which;

        pressable.Attributes.GetValueOrDefault("style", "").Should().Contain("width: 100%")
            .And.Contain("max-width: 640px", "the node stands in for what it built, the fill and the cap alike");
    }

    [Fact]
    public void AParentWhoseChildDoesNotFill_Hugs()
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill };
        row.Add(new Pressable(new AnimatedBuilder(1, _ => new Text("x"), from: 0), () => { }));

        Render(row).Children.Should().ContainSingle().Which.Attributes.GetValueOrDefault("style", "")
            .Should().NotContain("width: 100%");
    }
}
