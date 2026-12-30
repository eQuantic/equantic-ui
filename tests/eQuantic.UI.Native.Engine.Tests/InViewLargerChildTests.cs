using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A child larger than what it scrolls in never shows the part of itself a threshold asks for, so an
/// <see cref="InView"/> at 0.5 never reported a post three windows tall (#3351). It counts now when it fills that part of the
/// height and of the width it can take there, and a child that fits is asked what it always was.
/// <para>
/// The window is 200 by 100 in every case. The browser is asked the same cases in <c>tests/e2e/tests/in-view.spec.ts</c>.
/// </para>
/// </summary>
public class InViewLargerChildTests
{
    private const float Half = 0.5f;

    /// <summary>What an InView reported, in order, over the frames drawn of it.</summary>
    private sealed class Watch
    {
        private readonly BuildOwner _owner = new ComponentBoundary().Owner();

        public List<bool> Seen { get; } = [];

        public InView Of(float width, float height, float threshold = Half) =>
            new(new Box(new BoxStyle { Width = width, Height = height }), Seen.Add) { Threshold = threshold };

        /// <summary>One frame of <paramref name="node"/> in the window.</summary>
        public Watch Draw(VisualNode node)
        {
            PhotonRealizer.Realize(node, 200, 100, PhotonTheme.Instance, TestSettings.Light, new DisplayListBuilder(), owner: _owner);
            return this;
        }
    }

    /// <summary><paramref name="child"/> under <paramref name="space"/> pixels of nothing.</summary>
    private static Column Under(float space, VisualNode child)
    {
        var column = new Column(gap: 0);
        column.Add(new Box(new BoxStyle { Width = 200, Height = space }));
        column.Add(child);
        return column;
    }

    /// <summary>What a watch says of a child <paramref name="height"/> tall that starts <paramref name="top"/> down the
    /// window, drawn once.</summary>
    private static List<bool> At(float top, float height, float threshold = Half)
    {
        var watch = new Watch();
        return watch.Draw(Under(top, watch.Of(200, height, threshold))).Seen;
    }

    [Theory]
    [InlineData(70, 50, true)] // 30 of its 50 pixels show.
    [InlineData(80, 50, false)] // 20 of them, and 20 is a fifth of the window.
    [InlineData(50, 100, true)] // As tall as the window: half of the one is half of the other.
    [InlineData(52, 100, false)]
    public void AChildThatFits_IsAskedForThatPartOfItself(float top, float height, bool reported) =>
        At(top, height).Should().Equal(reported ? [true] : []);

    [Theory]
    [InlineData(40, 150, true)] // 60 pixels: more than half the window, and 0.4 of the child.
    [InlineData(60, 150, false)]
    [InlineData(40, 300, true)] // 60 pixels: 0.2 of a child that never shows more than a third.
    [InlineData(60, 300, false)]
    [InlineData(40, 3000, true)]
    public void AChildTallerThanTheWindow_CountsOnceItFillsThatPartOfIt(float top, float height, bool reported) =>
        At(top, height).Should().Equal(reported ? [true] : []);

    [Fact]
    public void AChildThatFillsTheWindow_ReachesAThresholdOfOne()
    {
        At(0, 300, threshold: 1).Should().Equal(true);
        At(10, 300, threshold: 1).Should().BeEmpty("a tenth of the window shows something else");
    }

    /// <summary>The two areas and the two lengths are divided apart, in singles, and may differ in the last bit: a child of any
    /// height that fills the window has to reach a threshold of 1.</summary>
    [Fact]
    public void AChildOfAnyHeightThatFillsTheWindow_ReachesAThresholdOfOne()
    {
        var heights = Enumerable.Range(0, 100).Select(step => 101 + step * 2.9f).ToList();

        heights.Where(height => !At(0, height, threshold: 1).SequenceEqual([true])).Should().BeEmpty();
    }

    [Fact]
    public void WithNoThreshold_AnySliverOfItStillCounts() => At(99, 300, threshold: 0).Should().Equal(true);

    /// <summary>Scrolled through from end to end: one report as it takes half the window, and one as it leaves it.</summary>
    [Fact]
    public void ScrolledThrough_ItReportsEachTransitionOnce()
    {
        var watch = new Watch();
        // The child starts 100 down, 300 tall, with a window's height after it.
        foreach (var offset in new float[] { 0, 30, 60, 100, 200, 300, 340, 360, 400 })
        {
            var page = Under(100, watch.Of(200, 300));
            page.Add(new Box(new BoxStyle { Width = 200, Height = 100 }));
            watch.Draw(new Box(new BoxStyle { Width = 200, Height = 100, Clip = true },
                new Stack { Children = { new Positioned(page) { Top = -offset, Start = 0 } } }));
        }

        watch.Seen.Should().Equal(true, false);
    }

    /// <summary>A picture that loads makes the child it is in taller than the window, and nothing has left the screen.</summary>
    [Fact]
    public void AChildThatGrowsOnTheScreen_IsStillOnIt()
    {
        var watch = new Watch();
        watch.Draw(Under(40, watch.Of(200, 50))).Draw(Under(40, watch.Of(200, 300)));

        watch.Seen.Should().Equal([true], "it fills 60 of the window's 100 pixels");
    }

    /// <summary>And where it grows past the end of the window, the part of it that shows is the part of a tall child.</summary>
    [Fact]
    public void AChildThatGrowsPastTheEndOfTheWindow_IsAskedAgainAtItsNewSize()
    {
        var watch = new Watch();
        watch.Draw(Under(60, watch.Of(200, 40)));
        watch.Seen.Should().Equal(true);

        watch.Draw(Under(60, watch.Of(200, 300)));
        watch.Seen.Should().Equal([true, false], "40 pixels are less than half the window");

        watch.Draw(Under(60, watch.Of(200, 60)));
        watch.Seen.Should().Equal([true, false, true], "and more than half of a child of 60");
    }

    /// <summary>A column narrower than the window never covers half of its area, however tall it is.</summary>
    [Fact]
    public void ANarrowColumn_IsMeasuredByTheHeightItCanTake()
    {
        var watch = new Watch();
        watch.Draw(Under(40, watch.Of(60, 300))).Seen.Should().Equal(true);
    }

    [Theory]
    [InlineData(80, true)] // 120 of the 200 pixels across.
    [InlineData(120, false)]
    public void AChildWiderThanTheWindow_IsMeasuredByTheWidthItCanTake(float left, bool reported)
    {
        var watch = new Watch();
        watch.Draw(new Stack
        {
            Children = { new Positioned(watch.Of(900, 50)) { Top = 0, Start = left } },
        });

        watch.Seen.Should().Equal(reported ? [true] : []);
    }

    /// <summary>In a scroll view, the room is the view's: 60 pixels here, so half of it is 30.</summary>
    [Theory]
    [InlineData(20, true)]
    [InlineData(40, false)]
    public void InAScrollView_TheRoomIsTheView(float top, bool reported)
    {
        var watch = new Watch();
        watch.Draw(new ScrollView(Under(top, watch.Of(200, 300))) { Width = 200, Height = 60 });

        watch.Seen.Should().Equal(reported ? [true] : []);
    }

    /// <summary>A list half out of the window has the room it is laid out with: a card that fits it is asked for its own part,
    /// and does not count for filling the little of the list that shows.</summary>
    [Fact]
    public void AListPartlyOutOfTheWindow_MakesNoCardCountEarly()
    {
        var watch = new Watch();
        // 30 pixels of the list show, and the card fills them all with half of itself.
        watch.Draw(Under(70, new ScrollView(Under(0, watch.Of(200, 60, threshold: 0.8f))) { Width = 200, Height = 100 }));

        watch.Seen.Should().BeEmpty();
    }

    /// <summary>A box that only clips hides a part of its child for good, and nobody scrolls to it: the child is asked for
    /// its own part of what the window has room for, as it was.</summary>
    [Fact]
    public void ABoxThatOnlyClips_LeavesTheRoomAsItIs()
    {
        var watch = new Watch();
        watch.Draw(new Box(new BoxStyle { Width = 200, Height = 40, Clip = true }, watch.Of(200, 100)));

        watch.Seen.Should().BeEmpty("40 of its 100 pixels show");
    }
}
