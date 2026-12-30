using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The vocabulary of a header that collapses (#1558): how far a <see cref="Pinned"/> gives up before it pins, the look a
/// box blends into as it does, and the mode a bar's background moves by. Each refusal is made where the value is
/// written and names what it refuses.
/// </summary>
public class AHeaderCollapsesVocabularyTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly Primitives.Spacer Title = new();

    [Fact]
    public void AHeaderCollapsesNothing_UnlessItSaysOtherwise() =>
        new Pinned(Title).CollapseExtent.Should().Be(0);

    [Fact]
    public void AHeaderKeepsTheExtentItCollapsesBy() =>
        new Pinned(Title, 56) { CollapseExtent = 144 }.CollapseExtent.Should().Be(144);

    [Theory]
    [InlineData(-1f)]
    [InlineData(-0.001f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void ANegativeOrUnboundedCollapseExtent_IsRefused_NamingIt(float extent)
    {
        var refuse = () => new Pinned(Title) { CollapseExtent = extent };

        refuse.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("CollapseExtent");
    }

    [Fact]
    public void ABoxHasNoCollapsedLook_UnlessItDeclaresOne()
    {
        new BoxStyle().Collapsed.Should().BeNull();
        new BoxStyle { Collapsed = null }.Collapsed.Should().BeNull();
    }

    [Fact]
    public void ACollapsedLookOfWhatInterpolates_IsKept()
    {
        var diff = new StyleDiff
        {
            Opacity = 0,
            Background = Theme.Surface,
            Foreground = Theme.TextPrimary,
            Border = new Border(1, Theme.TextSecondary),
            Elevation = 2,
            BackdropBlur = 12,
            Transform = Transform2D.Scale(1),
            Shadows = [],
        };

        new BoxStyle { Collapsed = diff }.Collapsed.Should().BeSameAs(diff);
    }

    [Fact]
    public void ACollapsedLookThatSetsAGradient_IsRefused_NamingBackground()
    {
        var refuse = () => new BoxStyle
        {
            Collapsed = new StyleDiff { Background = Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.TextPrimary) },
        };

        var thrown = refuse.Should().Throw<ArgumentException>().Which;
        thrown.Message.Should().Contain("Background");
        thrown.ParamName.Should().Be("Background");
    }

    /// <summary>Where a fill is laid or clipped does not blend, so a colour saying either is refused rather than read for
    /// its colour alone (#2528).</summary>
    [Theory]
    [InlineData(BoxArea.Padding, BoxArea.Border)]
    [InlineData(BoxArea.Border, BoxArea.Content)]
    public void ACollapsedLookThatSaysWhereItsColourIsLaidOrClipped_IsRefused_NamingBackground(BoxArea area, BoxArea clip)
    {
        var refuse = () => new BoxStyle
        {
            Collapsed = new StyleDiff { Background = new SolidBrush(Theme.Surface) { Area = area, ClipTo = clip } },
        };

        refuse.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("Background");
    }

    [Fact]
    public void ACollapsedLookThatWidensTheBorder_IsRefused_NamingBorder()
    {
        var refuse = () => new BoxStyle
        {
            Border = new Border(1, Theme.Border),
            Collapsed = new StyleDiff { Opacity = 0, Border = new Border(2, Theme.Border) },
        };

        var thrown = refuse.Should().Throw<ArgumentException>().Which;
        thrown.Message.Should().Contain("border");
        thrown.ParamName.Should().Be("Border");
    }

    [Fact]
    public void TheModesAreFluttersThree_InItsOrder()
    {
        Enum.GetNames<CollapseMode>().Should().Equal("Parallax", "Pin", "None");
        ((int)CollapseMode.Parallax).Should().Be(0);
    }
}
