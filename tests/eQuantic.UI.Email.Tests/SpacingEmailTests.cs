using System.Text;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Email.Tests;

/// <summary>
/// A message resolves a spacing step against the theme it is written in, to px (#2448): a mail client drops custom
/// properties, so a step has nowhere to be read later. A theme over part of the message gives that part its own scale,
/// as it gives it its own colours.
/// </summary>
public class SpacingEmailTests
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;
    private static readonly IAppTheme Six = Photon.With(spacing: SpaceScale.OnGrid(6));
    private static readonly Space S4 = new(SpaceStep.S4, 1);

    private static EmailVisitor VisitorIn(IAppTheme theme) => new(new ComponentContext(theme), new StringBuilder());

    [Fact]
    public void AStep_ResolvesToPx_OnTheThemeTheMessageIsWrittenIn()
    {
        VisitorIn(Photon).Resolve(S4).Should().Be(16);
        VisitorIn(Six).Resolve(S4).Should().Be(24);
        EmailRealizer.Px(VisitorIn(Six).Resolve(S4)).Should().Be("24px");
    }

    [Fact]
    public void ALiteral_IsItself_OnEveryScale()
    {
        VisitorIn(Six).Resolve(12).Should().Be(12);
        VisitorIn(Photon).Resolve(2 * new Space(SpaceStep.S2, 1)).Should().Be(16);
        VisitorIn(Six).Resolve(2 * new Space(SpaceStep.S2, 1)).Should().Be(24);
    }

    private static readonly Space TwiceS2 = 2 * new Space(SpaceStep.S2, 1);

    private static Text Line(string text) => new(text, TypeRole.BodyM);

    /// <summary>Every member of the layout vocabulary the medium realizes, given a step (#2468): px on the message's scale.</summary>
    [Fact]
    public void AStepInAMember_IsWrittenInPx_OnTheMessagesScale()
    {
        EmailRealizer.Lower(new Column(gap: S4) { Line("a"), Line("b") }, Six).Should()
            .Contain("<td style=\"height: 24px; line-height: 24px; font-size: 0\">");
        EmailRealizer.Lower(new Row(gap: TwiceS2) { Line("a"), Line("b") }, Six).Should()
            .Contain("<td style=\"width: 24px; font-size: 0\">");
        EmailRealizer.Lower(new Column(padding: new EdgeInsets(S4, 8, TwiceS2, 2)) { Line("a") }, Six).Should()
            .Contain("<td style=\"padding: 8px 24px 2px 24px\">");
        EmailRealizer.Lower(new Box(new BoxStyle { Padding = EdgeInsets.All(S4) }, Line("a")), Six).Should()
            .Contain("; padding: 24px\"");
        // Four sides that come out equal are one value, whichever of them were steps.
        EmailRealizer.Lower(new Box(new BoxStyle { Padding = new EdgeInsets(S4, 24, TwiceS2, 24) }, Line("a")), Six).Should()
            .Contain("; padding: 24px\"");
        // A step of no distance opens no gap and no shell, as a literal of none does.
        EmailRealizer.Lower(new Column(gap: new Space(SpaceStep.S4, 0)) { Line("a"), Line("b") }, Six).Should()
            .Be(EmailRealizer.Lower(new Column { Line("a"), Line("b") }, Six));
        EmailRealizer.Lower(new Column(gap: S4) { Line("a"), Line("b") }, Six).Should()
            .Be(EmailRealizer.Lower(new Column(gap: 24) { Line("a"), Line("b") }, Six));
    }

    /// <summary>The text part opens a blank line where the markup opens a gap: on a scale whose rung is nothing, neither does.</summary>
    [Fact]
    public void TheTextPart_OpensAGap_WhereTheScaleGivesTheStepOne()
    {
        string TextIn(IAppTheme theme, Space gap)
        {
            var text = new StringBuilder();
            new Column(gap: gap) { Line("a"), Line("b") }.Accept(new EmailTextVisitor(theme, text), default);
            return text.ToString();
        }

        var tight = Photon.With(spacing: SpaceScale.Default with { S4 = 0 });
        TextIn(Six, S4).Should().Be(TextIn(Six, 24)).And.NotBe(TextIn(Six, 0));
        TextIn(tight, S4).Should().Be(TextIn(tight, 0));
        EmailRealizer.Lower(new Column(gap: S4) { Line("a"), Line("b") }, tight).Should()
            .Be(EmailRealizer.Lower(new Column { Line("a"), Line("b") }, tight));
    }

    [Fact]
    public void AMemberInASection_ResolvesOnTheSectionsScale_AndTheOneBesideItOnTheMessages()
    {
        Column Lines() => new(gap: S4) { Line("a"), Line("b") };

        var html = EmailRealizer.Lower(new Column { Lines(), new Theme(Six, Lines()), Lines() }, Photon);

        System.Text.RegularExpressions.Regex.Matches(html, "line-height: (\\d+)px; font-size: 0").Select(match => match.Groups[1].Value)
            .Should().Equal("16", "24", "16");
    }

    /// <summary>A component below a section builds with the section's theme, and the one beside it with the message's.</summary>
    [Fact]
    public void ASectionOnAnotherGrid_BuildsItsComponentsWithItsOwnScale()
    {
        var html = EmailRealizer.Lower(new Column
        {
            new Reads(),
            new Theme(Six, new Reads()),
            new Reads(),
        }, Photon);

        html.Should().Contain(">16<").And.Contain(">24<");
        html.IndexOf(">24<", StringComparison.Ordinal).Should().BeGreaterThan(html.IndexOf(">16<", StringComparison.Ordinal));
        html.Split(">16<").Length.Should().Be(3, "the two components outside the section read the message's scale");
    }

    /// <summary>A component that writes the dp the step S4 is in the theme it builds with.</summary>
    private sealed class Reads : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text(context.Theme.Spacing.Resolve(new Space(SpaceStep.S4, 1)).ToString());
    }
}
