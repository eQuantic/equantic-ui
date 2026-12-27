using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <see cref="Transform2D"/>'s x is physical: a right-to-left direction moves the layout and not a translation, so a
/// component that travels a box sideways writes the x for the direction it builds in (#815, task 1.6). On Photon the frame
/// is laid out left to right and draws the translation as it is.
/// </summary>
public class ATranslationsXIsPhysicalTests
{
    [Fact]
    public void UnderRightToLeft_TheWebTranslatesTheSameWay()
    {
        using var tester = new ComponentTester(PhotonTheme.Instance);
        tester.Pump(new Directionality(TextDirection.RightToLeft,
            new Box(new BoxStyle { Width = 40, Height = 40, Transform = Transform2D.Translate(12) })));

        tester.Css.Should().Contain("translate(12px");
    }
}
