using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An <see cref="InView"/> answers for its child where it is DRAWN, as a browser's observer does (#3353): through what
/// moves or scales it, for a child with no area of its own, and to the pixel at the edge of the window. The browser's half
/// is <c>tests/e2e/tests/in-view.spec.ts</c>.
/// </summary>
public class InViewDrawnTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>What an InView says over the frames of <paramref name="scenes"/>, drawn one after the other in a window 200
    /// by 100.</summary>
    private static List<bool> Seen(params Func<Action<bool>, VisualNode>[] scenes)
    {
        var seen = new List<bool>();
        var owner = new ComponentBoundary().Owner();
        foreach (var scene in scenes)
            PhotonRealizer.Realize(scene(seen.Add), 200, 100, Theme, TestSettings.Light, new DisplayListBuilder(), owner: owner);
        return seen;
    }

    private static Box Sized(float width, float height) => new(new BoxStyle { Width = width, Height = height });

    /// <summary>A child <paramref name="before"/> down the page, 200 wide.</summary>
    private static Func<Action<bool>, VisualNode> Below(float before, float height, float threshold = 0) => say =>
        new Column(gap: 0) { Sized(200, before), new InView(Sized(200, height), say, threshold: threshold) };

    /// <summary>A child at the top of the page in a box that draws it somewhere else.</summary>
    private static Func<Action<bool>, VisualNode> Moved(Transform2D? transform, float threshold = 0) => say =>
        new Box(new BoxStyle { Width = 200, Height = 50, Transform = transform }, new InView(Sized(200, 50), say,
            threshold: threshold));

    /// <summary>A page of a carousel that waits beside the window is not on screen, whatever its layout says.</summary>
    [Fact]
    public void AChildDrawnOutOfTheWindow_IsNotOnScreen_UntilItIsBroughtIn()
    {
        Seen(Moved(Transform2D.Translate(0, 300))).Should().BeEmpty("it is drawn under the window");
        Seen(Moved(Transform2D.Translate(0, 300)), Moved(null)).Should().Equal(true);
        Seen(Moved(null), Moved(Transform2D.Translate(0, 300))).Should().Equal(true, false);
    }

    /// <summary>The transform may be the child's own, or that of what stands in an InView inside it.</summary>
    [Fact]
    public void AChildThatMovesItself_IsSeenWhereItDrawsItself()
    {
        static Box Own(float down) => new(new BoxStyle { Width = 200, Height = 50, Transform = Transform2D.Translate(0, down) });

        Seen(say => new InView(Own(300), say)).Should().BeEmpty("it draws itself under the window");
        Seen(say => new InView(Own(300), say), say => new InView(Own(0), say)).Should().Equal(true);
        Seen(say => new InView(new InView(Own(300), _ => { }), say)).Should().BeEmpty();
        Seen(say => new Box(new BoxStyle { Width = 200, Height = 50, Transform = Transform2D.Translate(0, 300) }, new InView(Own(-300), say)))
            .Should().Equal(new[] { true }, "it moves itself back into the window it was moved out of");
    }

    /// <summary>The part of it that shows is a part of what is drawn.</summary>
    [Fact]
    public void AChildDrawnHalfOut_IsAskedForThePartThatShows()
    {
        // Fifty tall and moved 80 down a window of 100: 20 of it show.
        Seen(Moved(Transform2D.Translate(0, 80), threshold: 0.5f)).Should().BeEmpty();
        Seen(Moved(Transform2D.Translate(0, 70), threshold: 0.5f)).Should().Equal(true);
    }

    /// <summary>An entrance that starts from nothing draws its child at a point, which is on screen where it stands, as a child with
    /// no area is. A browser answers the same.</summary>
    [Fact]
    public void AChildScaledToNothing_IsThePointItIsDrawnAt()
    {
        Seen(Moved(Transform2D.Scale(0), threshold: 0.5f), Moved(null, threshold: 0.5f)).Should().Equal(true);
        Seen(say => new Column(gap: 0) { Sized(200, 200), Moved(Transform2D.Scale(0))(say) }).Should().BeEmpty("it is under the window");
    }

    /// <summary>What a scroll view shows moves with it, and so does what it hides.</summary>
    [Fact]
    public void AListThatIsMoved_ShowsItsRowsWhereItIsDrawn()
    {
        Func<Action<bool>, VisualNode> List(float down, float before) => say =>
            new Box(new BoxStyle { Width = 200, Height = 40, Transform = Transform2D.Translate(0, down) },
                new ScrollView(new Column(gap: 0) { Sized(200, before), new InView(Sized(200, 20), say), Sized(200, 300) },
                    width: 200,
                    height: 40));

        Seen(List(50, before: 0)).Should().Equal(true);
        Seen(List(50, before: 45)).Should().BeEmpty("the list hides it, in the window or not");
        Seen(List(100, before: 0)).Should().BeEmpty("the whole list is under the window");
    }

    /// <summary>A mark of no height at the end of a list is how an app hears that its reader got there. Where it stands is
    /// on screen or it is not, and no part of it is asked for.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void AChildWithNoArea_IsOnScreenWhereItStands(float threshold)
    {
        Seen(Below(40, height: 0, threshold)).Should().Equal(true);
        Seen(Below(140, height: 0, threshold)).Should().BeEmpty();
        Seen(Below(140, height: 0, threshold), Below(100, height: 0, threshold)).Should().Equal(new[] { true },
            "it stands at the window's edge, as the end of a list scrolled to its end does");
        Seen(Below(40, height: 0, threshold), Below(140, height: 0, threshold)).Should().Equal(true, false);
    }

    /// <summary>One in a scroll view or a box that hides it is not.</summary>
    [Fact]
    public void AChildWithNoArea_ThatIsClippedAway_IsNotOnScreen()
    {
        Seen(say => new ScrollView(new Column(gap: 0) { Sized(200, 70), new InView(Sized(200, 0), say) },
            width: 200,
            height: 60))
            .Should().BeEmpty();
        Seen(say => new Box(new BoxStyle { Width = 200, Height = 40, Clip = true },
                new Column(gap: 0) { Sized(200, 50), new InView(Sized(200, 0), say) }))
            .Should().BeEmpty();
        Seen(say => new Column(gap: 0)
        {
            Sized(200, 150),
            new ScrollView(new Column(gap: 0) { new InView(Sized(200, 0), say), Sized(200, 300) },
                width: 200,
                height: 40),
        }).Should().BeEmpty("the list it is first in is under the window, and shows none of itself");
    }

    /// <summary>A section right under one that fills the window touches it and shows nothing.</summary>
    [Fact]
    public void AChildThatTouchesTheWindow_IsNotOnScreen()
    {
        Seen(Below(100, height: 40)).Should().BeEmpty();
        Seen(Below(100, height: 40), Below(99, height: 40)).Should().Equal(true);
    }

    /// <summary>The window is filled by the rows before it too, whose heights add up to its height and not to its last digit.</summary>
    [Fact]
    public void AChildUnderRowsThatFillTheWindow_IsNotOnScreen()
    {
        for (var rows = 2; rows < 60; rows++)
        {
            var row = 100f / rows;
            Seen(say =>
            {
                var page = new Column(gap: 0);
                for (var i = 0; i < rows; i++) page.Add(Sized(200, row));
                page.Add(new InView(Sized(200, 40), say));
                return page;
            }).Should().BeEmpty("{0} rows fill the window", rows);
        }
    }

    /// <summary>A child that shows whole reaches a threshold of 1 wherever it stands: its two edges, each a sum of its own,
    /// are not its height to the last digit.</summary>
    [Fact]
    public void AChildThatShowsWhole_ReachesAThresholdOfOne()
    {
        for (var before = 0f; before < 60; before += 0.7f)
        for (var height = 5.1f; height < 39; height += 3.3f)
            Seen(Below(before, height, threshold: 1)).Should().Equal(new[] { true }, "it is {0} tall and stands at {1}", height, before);
    }

    /// <summary>A part is between none and all of it: a browser refuses any other, and an InView here never answered.</summary>
    [Theory]
    [InlineData(-0.1f)]
    [InlineData(1.1f)]
    [InlineData(50f)]
    [InlineData(float.NaN)]
    public void AThresholdThatIsNoPart_IsRefused(float threshold)
    {
        var make = () => new InView(Sized(10, 10), _ => { }, threshold: threshold);
        make.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("threshold");
    }
}
