using eQuantic.UI.Native.Shell.Android;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The clock and the icons of Android's bars can be read over the app (#881). Android does not look at what is under them,
/// and nothing told it, so the clock was white over a light screen.
/// </summary>
public class BarContentsTests
{
    private static readonly EdgeInsets Bars = new(0, 48, 0, 24);

    [Fact]
    public void OverALightScreen_BothAreDark() =>
        BarContents.Over(ThemeMode.Light, Bars).Should().Be(new BarContents(Status: true, Navigation: true));

    [Fact]
    public void OverADarkScreen_BothAreLight() =>
        BarContents.Over(ThemeMode.Dark, Bars).Should().Be(new BarContents(Status: false, Navigation: false));

    /// <summary>Below Android 15 the view stands between the bars, whose ground is the system's own: nothing is said of them.</summary>
    [Theory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void WhereTheAppIsNotUnderTheBars_TheyAreTheSystems(ThemeMode mode) =>
        BarContents.Over(mode, default).Should().Be(default(BarContents)).And.Be(new BarContents(Status: null, Navigation: null));

    /// <summary>Each bar is answered for by itself: on its side, a phone's three buttons are at the side, and the status
    /// bar may be hidden.</summary>
    [Fact]
    public void EachBarIsAnsweredForByItself()
    {
        BarContents.Over(ThemeMode.Light, new EdgeInsets(0, 48, 0, 0)).Should().Be(new BarContents(Status: true, Navigation: null));
        BarContents.Over(ThemeMode.Light, new EdgeInsets(0, 0, 0, 24)).Should().Be(new BarContents(Status: null, Navigation: true));
        BarContents.Over(ThemeMode.Light, new EdgeInsets(48, 0, 0, 0)).Should().Be(new BarContents(Status: null, Navigation: true));
        BarContents.Over(ThemeMode.Light, new EdgeInsets(0, 0, 48, 0)).Should().Be(new BarContents(Status: null, Navigation: true));
    }
}
