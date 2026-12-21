using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.Windows.Graphics;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A type style's tracking is the space after every character, drawn and measured by every Photon shell as the web writes
/// it in <c>letter-spacing</c> (#2584). Only the approximate measurer read it, so CoreText and DirectWrite drew every role
/// at the font's own spacing, and Material 3's Label Large (0.1) or Display Large (-0.25) came out with the wrong one,
/// measured with a spacing it was not drawn with. A run of ten characters at a tracking of 2 is 20 wider than at 0, and
/// at a type scale its tracking grows with its size, in the ratio the web's em keeps.
/// <para>
/// Android's text service runs only on a device, which no host test reaches; its paint takes the tracking in ems.
/// </para>
/// </summary>
public class ATypeStylesTrackingIsDrawnTests
{
    private const string Run = "Handgloves";

    private static readonly TypeStyle Untracked = new(15, 20, FontWeight.Regular, 0f, 1.3f);
    private static readonly TypeStyle Tracked = Untracked with { Tracking = 2f };

    private static float Width(ITextMeasurer measurer, TypeStyle style, float typeScale = 1f) =>
        measurer.Measure(Run, style, typeScale, float.PositiveInfinity, 1).Width;

    /// <summary>The widths the measurer gives the run tracked and not, at a type scale, and what the tracking adds.</summary>
    private static void HoldsTheTracking(ITextMeasurer measurer, ITextRasterizer rasterizer, string shell)
    {
        (Width(measurer, Tracked) - Width(measurer, Untracked)).Should().BeApproximately(Run.Length * 2f, 0.5f,
            $"{shell} adds the tracking after each of the {Run.Length} characters, as the web's letter-spacing does");

        // At 1.2, the size is 18 and the tracking 2.4, the same ratio to it: 24 more.
        (Width(measurer, Tracked, 1.2f) - Width(measurer, Untracked, 1.2f)).Should().BeApproximately(Run.Length * 2.4f, 0.5f,
            $"{shell} grows the tracking with the type, as an em does");

        // Drawn as measured: the tracked raster is wider by the same, at the raster's scale.
        var plain = rasterizer.Rasterize(Run, Untracked, 1f, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;
        var spaced = rasterizer.Rasterize(Run, Tracked, 1f, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;
        ((float)(spaced.Width - plain.Width)).Should().BeApproximately(Run.Length * 2f * 2f, 3f,
            $"{shell} draws the run with the spacing it measured");
    }

    [MacFact]
    public void CoreText_DrawsAndMeasuresTheTracking()
    {
        var service = new CoreTextService();
        HoldsTheTracking(service, service, "CoreText");
    }

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_DrawsAndMeasuresTheTracking()
    {
        using var service = new DirectWriteTextService();
        HoldsTheTracking(service, service, "DirectWrite");
    }

    [Fact]
    public void TheApproximateMeasurer_MeasuresTheTrackingTheShellsDraw()
    {
        var measurer = ApproximateTextMeasurer.Instance;
        (Width(measurer, Tracked) - Width(measurer, Untracked)).Should().BeApproximately(Run.Length * 2f, 0.01f);
        (Width(measurer, Tracked, 1.2f) - Width(measurer, Untracked, 1.2f)).Should().BeApproximately(Run.Length * 2.4f, 0.01f,
            "it measured the tracking at its unscaled size before, where the shells draw it scaled");
    }
}
