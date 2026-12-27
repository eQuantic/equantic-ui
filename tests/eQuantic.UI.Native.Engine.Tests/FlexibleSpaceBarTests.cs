using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the flexible space of a collapsing bar is asked for (#1558): a background, how it moves while the bar collapses,
/// and how large the expanded title is drawn. It is a parameter object the bar reads, never a node, and it refuses where
/// it is written a title that would grow as the bar collapses.
/// </summary>
public class FlexibleSpaceBarTests
{
    [Fact]
    public void TheDefaults_AreFluttersOwn_AParallaxBackgroundAndATitleOneAndAHalfTimesLarger()
    {
        var space = new FlexibleSpaceBar();

        space.Background.Should().BeNull();
        space.CollapseMode.Should().Be(CollapseMode.Parallax);
        space.ExpandedTitleScale.Should().Be(1.5f);
    }

    [Fact]
    public void ItHoldsWhatItWasGiven()
    {
        var cover = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill });

        var space = new FlexibleSpaceBar(cover, CollapseMode.None, 2f);

        space.Background.Should().BeSameAs(cover);
        space.CollapseMode.Should().Be(CollapseMode.None);
        space.ExpandedTitleScale.Should().Be(2f);
    }

    [Fact]
    public void ATitleThatDoesNotShrinkAsTheBarCollapsesIsAllowed_ScaleOneIsNoScale()
    {
        new FlexibleSpaceBar(expandedTitleScale: 1f).ExpandedTitleScale.Should().Be(1f);
    }

    [Theory]
    [InlineData(0.99f)]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void AnExpandedTitleScaleBelowOneOrNotANumberIsRefusedWhereItIsWritten(float scale)
    {
        var write = () => new FlexibleSpaceBar(expandedTitleScale: scale);

        write.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("expandedTitleScale");
    }
}
