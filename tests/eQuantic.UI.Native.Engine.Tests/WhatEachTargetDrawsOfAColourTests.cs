using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Two facts about what a target draws of a colour, measured for #2568 (tasks 1.2 and 1.3) because a part's look and the
/// recipes read from it rest on them.
/// </summary>
public class WhatEachTargetDrawsOfAColourTests
{
    /// <summary>
    /// A border's colour beside a width of 0, which every button's box carried (the box said the strong border colour and no
    /// width): neither target draws anything for it, so a recipe that states no outline leaves the colour null, and the box
    /// it builds draws what the old one drew. Measured as the markup and rules the web lowers and the pixels Photon paints
    /// of the same box with and without the colour.
    /// </summary>
    [Fact]
    public void ABordersColour_BesideAWidthOfZero_IsDrawnByNeitherTarget()
    {
        var plain = new BoxStyle { Width = 60, Height = 30, Background = new ColorToken(Color.FromRgb(0x20, 0x80, 0x40)) };
        var coloured = plain with { BorderColor = new ColorToken(Color.FromRgb(0xFF, 0x00, 0x00)), BorderWidth = 0 };

        string Web(BoxStyle style)
        {
            using var tester = new ComponentTester();
            tester.Pump(new Box(style, new Text("x")));
            return tester.Html + tester.Css;
        }
        byte[] Pixels(BoxStyle style)
        {
            using var tester = new PhotonTester(width: 80, height: 50);
            tester.Pump(new Box(style, new Text("x")));
            return tester.ReadPixelsSrgb();
        }

        Web(coloured).Should().Be(Web(plain), "the web writes no border for a width of 0, whatever the colour");
        Pixels(coloured).Should().Equal(Pixels(plain), "Photon paints no border for a width of 0, whatever the colour");
    }

    /// <summary>
    /// A translucent layer laid over a container, each target's own blending against <see cref="Color.Over"/>. White at 20 of
    /// 255 over #6750A4 (Material's state layer over its primary, at a hover's 0.08), the arithmetic read back from the
    /// reference backend Photon is held to and from Chrome (a canvas read of a page of two boxes, headless, on 2026-12-21):
    /// <list type="bullet">
    /// <item><c>Color.Over</c>: 115, 94, 171, rounding to the nearest;</item>
    /// <item>Chrome: 114, 93, 171, which truncates what it composites;</item>
    /// <item>the reference backend: read below.</item>
    /// </list>
    /// No channel is more than 1 apart, which is under the 2 the golden harness tolerates, so a recipe's composite
    /// is the colour both targets would have drawn.
    /// </summary>
    [Fact]
    public void ALayerOverAContainer_IsBlendedWithinOneOfWhatColorOverSays()
    {
        var container = new Color(0x67, 0x50, 0xA4, 255);
        var layer = new Color(255, 255, 255, 20);
        var over = layer.Over(container);
        over.Should().Be(new Color(115, 94, 171, 255));

        // What Chrome composites, measured.
        var chrome = new Color(114, 93, 171, 255);
        Within(over, chrome, 1);

        using var tester = new PhotonTester(width: 100, height: 100);
        var inner = new Box(new BoxStyle { Width = 100, Height = 100, Background = new ColorToken(layer) });
        tester.Pump(new Box(new BoxStyle { Width = 100, Height = 100, Background = new ColorToken(container) }, inner));
        var pixels = tester.ReadPixelsSrgb();
        var i = (50 * 100 + 50) * 4;
        var photon = new Color(pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]);
        Within(over, photon, 1);
    }

    private static void Within(Color expected, Color actual, int tolerance)
    {
        Math.Abs(expected.R - actual.R).Should().BeLessThanOrEqualTo(tolerance, $"red of {actual} against {expected}");
        Math.Abs(expected.G - actual.G).Should().BeLessThanOrEqualTo(tolerance, $"green of {actual} against {expected}");
        Math.Abs(expected.B - actual.B).Should().BeLessThanOrEqualTo(tolerance, $"blue of {actual} against {expected}");
    }
}
