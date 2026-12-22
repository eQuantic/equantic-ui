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
