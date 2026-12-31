using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What an item of a flex line may give back is said by its size ALONG the line, and by nothing it states across it. A size of
/// either side wrote <c>flex-shrink: 0</c>, so a box that filled a row and stated its height kept the whole row and pushed
/// what stood beside it out (#3006), and one the window sizes was squeezed where Photon keeps it (#3007). Where a browser puts
/// the boxes is <c>tests/e2e/tests/flexible-shares.spec.ts</c>'s to say.
/// </summary>
public class ASizeOnTheLineTests
{
    private static readonly Dictionary<string, Func<SizeValue, SizeValue, VisualNode>> Nodes = new()
    {
        ["box"] = (width, height) => new Box(new BoxStyle { Width = width, Height = height }),
        ["row"] = (width, height) => new Row { Width = width, Height = height },
        ["column"] = (width, height) => new Column { Width = width, Height = height },
        ["stack"] = (width, height) => new Stack { Width = width, Height = height },
        ["grid"] = (width, height) => new Grid([GridTrack.Flex(1)]) { Width = width, Height = height },
        ["web frame"] = (width, height) => new WebFrame(WebContent.Url("https://example.com"), "Example", width: width, height: height),
        ["scroller"] = (width, height) => new ScrollView(new Box(default)) { Width = width, Height = height },
        ["table"] = (width, height) => new TableViewport(new UniformTableSpans(1, 20), new UniformTableSpans(1, 20), new TableScroll())
        {
            Width = width, Height = height,
        },
        ["component"] = (width, height) => new Holds(new Box(new BoxStyle { Width = width, Height = height })),
    };

    public static TheoryData<string> Kinds() => [.. Nodes.Keys];

    private sealed class Holds(VisualNode held) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => held;
    }

    /// <summary>What the item alone in a row, or in a column, says of itself.</summary>
    private static Dictionary<string, string> Item(bool row, VisualNode item)
    {
        FlexNode line = row ? new Row() : new Column();
        line.Add(item);
        return Declarations(WebRealizer.Lower(line, PhotonTheme.Instance).Render().Children.Should().ContainSingle().Which);
    }

    /// <summary>The item with one size along the line and one across it.</summary>
    private static Dictionary<string, string> Item(bool row, string kind, SizeValue along, SizeValue across) =>
        Item(row, row ? Nodes[kind](along, across) : Nodes[kind](across, along));

    private static Dictionary<string, string> Declarations(HtmlNode node) =>
        node.Attributes["style"]!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(declaration => declaration.Split(':', 2))
            .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim());

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ASizeAcrossTheLine_KeepsNoneOfIt(string kind)
    {
        foreach (var across in (SizeValue[])[30, SizeValue.WindowMinus(100)])
        {
            Item(row: true, kind, SizeValue.Fill, across).Should().NotContainKey("flex-shrink").And.Contain("min-width", "0");
            Item(row: false, kind, SizeValue.Fill, across).Should().NotContainKey("flex-shrink").And.Contain("min-height", "0");
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ASizeOnTheLine_IsNotSqueezed(string kind)
    {
        foreach (var along in (SizeValue[])[240, SizeValue.WindowMinus(100)])
            foreach (var row in (bool[])[true, false])
                foreach (var across in (SizeValue[])[SizeValue.Hug, SizeValue.Fill, 30])
                    Item(row, kind, along, across).Should().Contain("flex-shrink", "0", $"{along} is what the item takes of the line");
    }

    /// <summary>A minimum is written for what fills the line it stands in, and across the line it says nothing.</summary>
    [Theory]
    [InlineData("stack")]
    [InlineData("grid")]
    [InlineData("web frame")]
    public void WhatFillsAcrossTheLine_WritesNoMinimumThere(string kind)
    {
        Item(row: true, kind, 240, SizeValue.Fill).Should().NotContainKeys("min-width", "min-height");
        Item(row: false, kind, 240, SizeValue.Fill).Should().NotContainKeys("min-width", "min-height");
    }

    /// <summary>What cuts what it holds, or says a least size, has no floor of its own in CSS, so the line would squeeze it to
    /// nothing, or to that least: a number across the line still holds it, as before.</summary>
    [Fact]
    public void ABoxWithNoFloorOfItsOwn_IsHeldByTheNumberAcross()
    {
        foreach (var across in (SizeValue[])[30, SizeValue.WindowMinus(100)])
        {
            Item(row: true, new Box(new BoxStyle { Height = across, Clip = true })).Should().Contain("flex-shrink", "0");
            Item(row: true, new Box(new BoxStyle { Height = across, MinWidth = 44 })).Should().Contain("flex-shrink", "0");
            Item(row: false, new Box(new BoxStyle { Width = across, Clip = true })).Should().Contain("flex-shrink", "0");
            Item(row: false, new Box(new BoxStyle { Width = across, MinHeight = 44 })).Should().Contain("flex-shrink", "0");
        }

        Item(row: true, new Box(new BoxStyle { Height = 30, MinHeight = 44 })).Should().NotContainKey("flex-shrink");
        Item(row: true, new Box(new BoxStyle { Width = SizeValue.Fill, Height = 30, Clip = true })).Should().NotContainKey("flex-shrink");
        Item(row: true, new Box(new BoxStyle { Clip = true })).Should().NotContainKey("flex-shrink");
    }

    /// <summary>A box in a box stands on no line it knows of, and the one around it may be a column that holds it to a cap: a
    /// number of either side stands, and a size of the window's gives way (#3108).</summary>
    [Fact]
    public void WithNoLine_ANumberOfEitherSideStands_AndAWindowsSizeGivesWay()
    {
        static Dictionary<string, string> Held(SizeValue width, SizeValue height) => Declarations(WebRealizer.Lower(
            new Box(new BoxStyle { MaxHeight = 120 }, new Box(new BoxStyle { Width = width, Height = height })),
            PhotonTheme.Instance).Render().Children.Should().ContainSingle().Which);

        Held(240, SizeValue.Hug).Should().Contain("flex-shrink", "0");
        Held(SizeValue.Hug, 240).Should().Contain("flex-shrink", "0");
        Held(SizeValue.Hug, SizeValue.WindowMinus(0)).Should().NotContainKey("flex-shrink");
    }
}
