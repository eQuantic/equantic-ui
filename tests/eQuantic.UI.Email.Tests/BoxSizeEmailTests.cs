using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>A box keeps the size and the ink it was given (#3442). <see cref="StyleCoverageTests"/> says each member is written,
/// <see cref="MessageInTheBrowserTests"/> what it measures, and this what an engine that reads only attributes is told.</summary>
public class BoxSizeEmailTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static string Html(VisualNode node) => EmailRealizer.Lower(node, Theme);

    private static string Hex(ColorToken token) => EmailRealizer.Literal(token, Theme);

    [Fact]
    public void ASizeIsAnAttributeAndAStyle() =>
        Html(new Box(new BoxStyle { Width = 60, Height = 40 }, new Text("AB"))).Should()
            .Contain("<table role=\"presentation\" width=\"60\" height=\"40\" ").And.Contain("; width: 60px; max-width: 100%; height: 40px\">");

    /// <summary>The attribute is a whole number, and a hairline is never the 0 that Word's engine draws as nothing.</summary>
    [Fact]
    public void AnAttributeIsTheNearestWholePixel_AndNeverZero() =>
        Html(new Box(new BoxStyle { Width = 79.9f, Height = 0.5f })).Should()
            .Contain("width=\"80\" height=\"1\"").And.Contain("width: 79.9px; max-width: 100%; height: 0.5px");

    [Fact]
    public void AMaximumHoldsAStatedWidth() =>
        Html(new Box(new BoxStyle { Width = 300, MaxWidth = 120 }, new Text("AB"))).Should().Contain("width=\"120\"");

    [Fact]
    public void ABoxThatStatesNoSizeIsAsWideAsItsPlace() =>
        Html(new Box(new BoxStyle { Padding = EdgeInsets.All(8) }, new Text("AB"))).Should().StartWith(
            "<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse: collapse; table-layout: fixed\">"
            + "<tr><td style=\"vertical-align: top; padding: 8px\">");

    [Fact]
    public void ASideFollowsFromTheOtherAndTheAspect() =>
        Html(new Box(new BoxStyle { Width = 160, AspectRatio = 2 })).Should().Contain("width=\"160\" height=\"80\"");

    [Fact]
    public void AMaximumHoldsAStatedHeight() =>
        Html(new Box(new BoxStyle { Height = 300, MaxHeight = 120 }, new Text("AB"))).Should().Contain("height=\"120\"");

    /// <summary>The minimum is the whole box's and a cell's height is its content's: 100, less 6 and 4 of padding and the border's 2 and 2.</summary>
    [Fact]
    public void AMinimumHeightCountsWhatSurroundsTheContent() =>
        Html(new Box(new BoxStyle { MinHeight = 100, Padding = new EdgeInsets(8, 6, 8, 4), Border = new Border(2, Theme.Border) }, new Text("AB")))
            .Should().Contain("<td height=\"86\" style=\"").And.Contain("; height: 86px\">");

    [Fact]
    public void ATextTakesTheInkOfTheNearestBoxThatStatesOne()
    {
        var (outer, inner, own) = (Theme.Colors(Variant.Destructive).Base, Theme.Colors(Variant.Info).Base, Theme.TextMuted);
        var children = new Column(gap: 0);
        children.Add(new Text("outer"));
        children.Add(new Box(new BoxStyle { Foreground = inner }, new Text("inner")));
        children.Add(new Box(new BoxStyle { Padding = EdgeInsets.All(4) }, new Text("through")));
        children.Add(new Text("own", color: own));
        var all = new Column(gap: 0);
        all.Add(new Box(new BoxStyle { Foreground = outer }, children));
        all.Add(new Text("after"));

        var html = Html(all);

        html.Should().Contain($"color: {Hex(outer)}\">outer<").And.Contain($"color: {Hex(inner)}\">inner<")
            .And.Contain($"color: {Hex(outer)}\">through<").And.Contain($"color: {Hex(own)}\">own<")
            .And.Contain($"color: {Hex(Theme.TextPrimary)}\">after<");
    }

    [Fact]
    public void ASectionInAnotherThemeKeepsTheInkOfTheBoxAroundIt()
    {
        var ink = Theme.Colors(Variant.Destructive).Base;

        Html(new Box(new BoxStyle { Foreground = ink }, new Theme(MaterialLike, new Text("section")))).Should()
            .Contain($"color: {Hex(ink)}\">section<");
    }

    private static readonly IAppTheme MaterialLike = PhotonTheme.Instance.With();
}
