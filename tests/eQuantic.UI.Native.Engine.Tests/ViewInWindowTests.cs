using eQuantic.UI.Native.Shell.Android;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an Android app is told covers its view (#3304). The system measures the bars and the keyboard from the window's
/// edges, and below Android 15 the view stands between the bars: read as the view's own, each of them was padded twice.
/// The windows are the ones a Pixel 6 answered, 1080 by 2400 at 2.625 pixels to a dp.
/// </summary>
public class ViewInWindowTests
{
    private const float Density = 2.625f;

    [Fact]
    public void AViewThatIsTheWholeWindow_IsCoveredByEveryBar()
    {
        var view = new ViewInWindow(0, 0, 1080, 2400, 1080, 2400);

        view.Covered(0, 128, 0, 63, Density).Should().Be(new EdgeInsets(0, 128 / Density, 0, 63 / Density));
    }

    [Fact]
    public void AViewBetweenTheBars_IsCoveredByNone()
    {
        var view = new ViewInWindow(0, 128, 1080, 2209, 1080, 2400);

        view.Covered(0, 128, 0, 63, Density).Should().Be(default(EdgeInsets));
    }

    [Fact]
    public void AViewUnderPartOfABar_IsCoveredByThatPart()
    {
        var view = new ViewInWindow(0, 100, 1080, 2260, 1080, 2400);

        view.Covered(0, 128, 0, 63, 1).Should().Be(new EdgeInsets(0, 28, 0, 23));

        // And on its side, a view that stands away from the window's left is covered on the right by what reaches it.
        new ViewInWindow(100, 0, 2200, 1080, 2400, 1080).Covered(128, 0, 126, 0, 1).Should().Be(new EdgeInsets(28, 0, 26, 0));
    }

    [Fact]
    public void ABarBesideTheView_IsReadFromItsOwnSide()
    {
        // On its side, the phone's three buttons stand at the right and its cutout at the left.
        new ViewInWindow(0, 0, 2400, 1080, 2400, 1080).Covered(128, 0, 126, 0, 1).Should().Be(new EdgeInsets(128, 0, 126, 0));
        new ViewInWindow(128, 0, 2146, 1080, 2400, 1080).Covered(128, 0, 126, 0, 1).Should().Be(default(EdgeInsets));
    }

    [Fact]
    public void AKeyboard_CoversTheViewThatReachesUnderIt_AndNotTheOneThatEndsAboveIt()
    {
        new ViewInWindow(0, 0, 1080, 2400, 1080, 2400).Covered(0, 0, 0, 900, 1).Should().Be(new EdgeInsets(0, 0, 0, 900));
        new ViewInWindow(0, 128, 1080, 1372, 1080, 2400).Covered(0, 0, 0, 900, 1).Should().Be(default(EdgeInsets));
    }

    [Fact]
    public void AViewPastTheWindowsEdge_IsCoveredByTheBarAlone()
    {
        var view = new ViewInWindow(-40, -40, 1160, 2480, 1080, 2400);

        view.Covered(10, 128, 10, 63, 1).Should().Be(new EdgeInsets(10, 128, 10, 63));
    }
}
