using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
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
/// Android's text service runs only on a device, which no host test reaches. Its paint takes the tracking in ems, and
/// what is held here is the conversion it hands the paint and that it hands it: the shell's own source is read for the
/// paint's letter spacing set from <see cref="TextTracking.Ems"/>.
/// </para>
/// </summary>
public class ATypeStylesTrackingIsDrawnTests
{
    private const string Run = "Handgloves";

    private static readonly TypeStyle Untracked = new(15, 20, FontWeight.Regular, 0f, TypeScaling.Platform);
    private static readonly TypeStyle Tracked = Untracked with { Tracking = 2f };

    private static float Width(ITextMeasurer measurer, TypeStyle style, float factor = 1f) =>
        measurer.Measure(Run, style, TypeScale.Proportional(factor), float.PositiveInfinity, 1).Width;

    /// <summary>The widths the measurer gives the run tracked and not, at a type scale, and what the tracking adds.</summary>
    private static void HoldsTheTracking(ITextMeasurer measurer, ITextRasterizer rasterizer, string shell)
    {
        (Width(measurer, Tracked) - Width(measurer, Untracked)).Should().BeApproximately(Run.Length * 2f, 0.5f,
            $"{shell} adds the tracking after each of the {Run.Length} characters, as the web's letter-spacing does");

        // At 1.2, the size is 18 and the tracking 2.4, the same ratio to it: 24 more.
        (Width(measurer, Tracked, 1.2f) - Width(measurer, Untracked, 1.2f)).Should().BeApproximately(Run.Length * 2.4f, 0.5f,
            $"{shell} grows the tracking with the type, as an em does");

        // Drawn as measured: the tracked raster is wider by the same, at the raster's scale.
        var plain = rasterizer.Rasterize(Run, Untracked, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;
        var spaced = rasterizer.Rasterize(Run, Tracked, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!;
        ((float)(spaced.Width - plain.Width)).Should().BeApproximately(Run.Length * 2f * 2f, 3f,
            $"{shell} draws the run with the spacing it measured");
    }

    /// <summary>
    /// A tracked run takes no optional ligature, as CSS asks of letter-spacing: each of the six letters of "office" is
    /// followed by the tracking, in a face that joins its ffi when it is untracked. A ligature left joined takes one
    /// tracking for its three letters. The trackings are as small as a role's own, 2.5 at 140 being Material 3's Body
    /// Medium at ten times its size: a text engine may split the letters only past a larger one, as Android's does
    /// (0.03em, where these are 0.018em and 0.025em).
    /// <para>Two tracked runs are compared, and never a tracked one with the plain one: three letters apart are not as
    /// wide as the glyph that joins them, 3 wider in Calibri at this size.</para>
    /// </summary>
    private static void SpacesEveryLetterOfALigature(ITextMeasurer measurer, string family)
    {
        FaceResolution.Clear();
        var plain = new TypeStyle(140, 200, FontWeight.Regular, 0f, TypeScaling.Platform) { Family = new FontFamily(family) };
        float Width(TypeStyle style) => measurer.Measure("office", style, TypeScale.None, float.PositiveInfinity, 1).Width;

        (Width(plain with { Tracking = 3.5f }) - Width(plain with { Tracking = 2.5f })).Should().BeApproximately(6, 0.5f,
            $"every letter of the word in {family} is followed by the tracking, so one more adds six");
        FaceResolution.Unresolved.Should().BeEmpty($"the case says nothing in a face that is not {family}");
    }

    /// <summary>
    /// The tracking adds to the kerning and takes none of it, as in CSS: a word of kerned pairs is wider by its six
    /// trackings and nothing else. On DirectWrite the features a run names replace the ones it is shaped with by
    /// itself, so naming the ligatures alone drew "AVAVAV" unkerned.
    /// </summary>
    private static void KeepsTheKerning(ITextMeasurer measurer, string family)
    {
        FaceResolution.Clear();
        var plain = new TypeStyle(140, 200, FontWeight.Regular, 0f, TypeScaling.Platform) { Family = new FontFamily(family) };
        float Width(string text, TypeStyle style) => measurer.Measure(text, style, TypeScale.None, float.PositiveInfinity, 1).Width;

        var kerned = Width("AVAVAV", plain);
        kerned.Should().BeLessThan(3 * (Width("A", plain) + Width("V", plain)) - 20,
            $"the case says nothing in a face that kerns none of these pairs, and {family} does");
        (Width("AVAVAV", plain with { Tracking = 2.5f }) - kerned).Should().BeApproximately(6 * 2.5f, 0.5f,
            $"the pairs stay kerned in {family}");
        FaceResolution.Unresolved.Should().BeEmpty($"the case says nothing in a face that is not {family}");
    }

    /// <summary>
    /// A negative tracking takes the room after the last letter as after every other, so the letter is wider than what is
    /// left for it, and the raster holds its ink past the text's edge: a "k" in <see cref="PhotonTheme"/>'s Title, 20 at
    /// -0.2, would lose 0.4 of a dp.
    /// The letter is drawn as it is with no tracking, and its text is as wide as it measured, in a box and in the widest
    /// float, which a field asks for while it is edited.
    /// </summary>
    private static void KeepsTheInkOfTheLastLetter(ITextMeasurer measurer, ITextRasterizer rasterizer, string shell)
    {
        var tight = Untracked with { Size = 17, Tracking = -2f };
        foreach (var (align, room) in new[] { (TextAlignment.Start, 40f), (TextAlignment.Start, float.MaxValue), (TextAlignment.End, 40f) })
        {
            TextRaster Draw(TypeStyle style) => rasterizer.Rasterize("k", style, TypeScale.None, room, 1, 2f, align)!;
            static int Ink(TextRaster raster) => raster.Alpha.Sum(alpha => alpha);

            var drawn = Draw(tight);
            var whole = Ink(Draw(tight with { Tracking = 0f }));
            Ink(drawn).Should().BeCloseTo(whole, (uint)(whole / 50), $"{shell} draws the letter whole, aligned to the {align} of {room}");
            var width = align == TextAlignment.Start ? measurer.Measure("k", tight, TypeScale.None, room, 1).Width : room;
            ((float)(drawn.Width - drawn.PadRight)).Should().BeApproximately(width * 2f, 1.01f,
                $"{shell} says how much of the raster is past the text, aligned to the {align} of {room}");
        }
    }

    /// <summary>The ink of a line cut with an ellipsis is the ink of what is left of it: the raster ends with the line, and
    /// not where the text it cut would have.</summary>
    private static void HoldsNoInkOfWhatItCut(ITextRasterizer rasterizer, string shell)
    {
        foreach (var tracking in new[] { 0f, 2f, -0.4f })
        {
            var cut = rasterizer.Rasterize($"{Run} {Run} {Run}", Untracked with { Tracking = tracking }, TypeScale.None, 100f, 1, 2f, TextAlignment.Start)!;
            cut.PadRight.Should().BeLessThan(10, $"{shell} holds no letter past the cut at a tracking of {tracking}");
            cut.Width.Should().BeInRange(100, 210, $"{shell} draws the line it cut, in the 200 pixels it was given");
        }
    }

    /// <summary>A run laid out again in exactly the width it measured is the same line, whole: a layout asks that of every
    /// text it measured, and a tracking counted in one of the two and not in the other would cut its end.</summary>
    private static void FitsTheWidthItMeasured(ITextMeasurer measurer, ITextRasterizer rasterizer, string shell)
    {
        foreach (var tracking in new[] { 2f, 0.1f, -0.4f, -2f })
        {
            var style = Untracked with { Tracking = tracking };
            var free = measurer.Measure(Run, style, TypeScale.None, float.PositiveInfinity, 1);
            var held = measurer.Measure(Run, style, TypeScale.None, free.Width, 1);

            held.Lines.Should().ContainSingle().Which.Ellipsized.Should().BeFalse($"{shell} cuts nothing at a tracking of {tracking}");
            held.Width.Should().BeApproximately(free.Width, 0.01f, $"{shell} measures the same line at a tracking of {tracking}");
            rasterizer.Rasterize(Run, style, TypeScale.None, free.Width, 1, 2f, TextAlignment.Start)!.Width.Should().Be(
                rasterizer.Rasterize(Run, style, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start)!.Width,
                $"{shell} draws the same line at a tracking of {tracking}");
        }
    }

    [MacFact]
    public void CoreText_KeepsTheInkOfTheLastLetter()
    {
        var service = new CoreTextService();
        KeepsTheInkOfTheLastLetter(service, service, "CoreText");
    }

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_KeepsTheInkOfTheLastLetter()
    {
        using var service = new DirectWriteTextService();
        KeepsTheInkOfTheLastLetter(service, service, "DirectWrite");
    }

    [MacFact]
    public void CoreText_HoldsNoInkOfWhatItCut() => HoldsNoInkOfWhatItCut(new CoreTextService(), "CoreText");

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_HoldsNoInkOfWhatItCut()
    {
        using var service = new DirectWriteTextService();
        HoldsNoInkOfWhatItCut(service, "DirectWrite");
    }

    [MacFact]
    public void CoreText_FitsTheWidthItMeasured()
    {
        var service = new CoreTextService();
        FitsTheWidthItMeasured(service, service, "CoreText");
    }

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_FitsTheWidthItMeasured()
    {
        using var service = new DirectWriteTextService();
        FitsTheWidthItMeasured(service, service, "DirectWrite");
    }

    /// <summary>The ink a raster holds past its text is no part of the text's width: a field's caret stands after the
    /// letters, where it stands with none, at the end of the value and in the middle of it, and the platform's candidate
    /// window is told the same place.</summary>
    [Theory]
    [InlineData(4)]
    [InlineData(2)]
    public void InkPastTheText_MovesNoCaret(int caret)
    {
        (IReadOnlyList<Rect> Filled, Rect? Told) Draw(int padRight)
        {
            var host = new PhotonHost(new TextEntry("code", _ => { }, label: "Code"), PhotonTheme.Instance, TestSettings.Light, 200, 60)
                { TextRasterizer = new LeaningRasterizer(padRight) };
            host.RenderFrame(new DisplayListBuilder());
            var field = host.LastFrame!.TextRegions.Single().Bounds;
            host.PressDown(field.Right - 1, field.Center.Y);
            host.PressUp(field.Right - 1, field.Center.Y);
            for (var i = 4; i > caret; i--) host.KeyDown("ArrowLeft", KeyModifiers.None);
            host.CaretIndex.Should().Be(caret);
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder);
            return ([.. builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
                .Select(command => command.Shape.Rect)], host.CaretRect());
        }

        var upright = Draw(0);
        upright.Filled.Should().Contain(rect => rect.Width <= 2 && rect.Height > 10, "the case says nothing with no caret drawn");
        upright.Told.Should().NotBeNull("the case says nothing of a caret the host does not tell");
        var leaning = Draw(6);
        leaning.Filled.Should().Equal(upright.Filled);
        leaning.Told.Should().Be(upright.Told, "a candidate window opens under the caret that is drawn");
    }

    /// <summary>A gradient runs across the text and not across the ink past it, as on the web, where the box is the
    /// element's: the raster is drawn whole, and the colours stay where they are with none.</summary>
    [Fact]
    public void InkPastTheText_MovesNoGradient()
    {
        DrawCommand Draw(int padRight)
        {
            var theme = PhotonTheme.Instance;
            var host = new PhotonHost(new Text("code", TypeRole.BodyM, gradient: Brush.Linear(GradientDirection.ToRight, theme.Scrim, theme.Border)),
                theme, TestSettings.Light, 200, 60) { TextRasterizer = new LeaningRasterizer(padRight) };
            var builder = new DisplayListBuilder();
            host.RenderFrame(builder);
            return builder.Build().Commands.ToArray().Single(command => command.Paint.Kind == PaintKind.LinearGradient);
        }

        var (upright, leaning) = (Draw(0), Draw(6));
        leaning.Shape.Rect.Width.Should().Be(upright.Shape.Rect.Width + 6, "the ink past the text is drawn");
        (leaning.Paint.GradientStart, leaning.Paint.GradientEnd).Should().Be((upright.Paint.GradientStart, upright.Paint.GradientEnd));
    }

    /// <summary>8 pixels a character, and ink past the last one.</summary>
    private sealed class LeaningRasterizer(int padRight) : ITextRasterizer
    {
        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
            float scale, TextAlignment align)
        {
            if (content.Length == 0) return null;
            var width = (int)(content.Length * 8 * scale) + padRight;
            var height = (int)(style.LineHeight * scale);
            return new TextRaster(width, height, new byte[width * height], PadRight: padRight);
        }
    }

    [MacFact]
    public void CoreText_KeepsTheKerning() => KeepsTheKerning(new CoreTextService(), "Helvetica Neue");

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_KeepsTheKerning()
    {
        using var service = new DirectWriteTextService();
        KeepsTheKerning(service, "Calibri");
    }

    /// <summary>Segoe Script joins its letters with contextual alternates, which a list of features also
    /// replaces.</summary>
    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_KeepsTheContextualAlternates()
    {
        FaceResolution.Clear();
        using var service = new DirectWriteTextService();
        var plain = new TypeStyle(140, 200, FontWeight.Regular, 0f, TypeScaling.Platform) { Family = new FontFamily("Segoe Script") };
        float Width(TypeStyle style) => service.Measure("hello well", style, TypeScale.None, float.PositiveInfinity, 1).Width;

        (Width(plain with { Tracking = 2.5f }) - Width(plain)).Should().BeApproximately(10 * 2.5f, 0.5f,
            "the letters keep the forms that join them, and are only spaced");
        FaceResolution.Unresolved.Should().BeEmpty("the case says nothing in a face that is not Segoe Script");
    }

    [MacFact]
    public void CoreText_SpacesEveryLetterOfALigature() => SpacesEveryLetterOfALigature(new CoreTextService(), "Helvetica Neue");

    [WindowsFact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public void DirectWrite_SpacesEveryLetterOfALigature()
    {
        using var service = new DirectWriteTextService();
        SpacesEveryLetterOfALigature(service, "Calibri");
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
    public void Android_TakesTheTrackingInEms_TheRatioTheWebWrites()
    {
        TextTracking.Ems(Untracked with { Tracking = 1.5f }, TypeScale.None).Should().BeApproximately(0.1f, 1e-6f, "1.5 at 15 is a tenth of an em");
        TextTracking.Ems(Untracked with { Tracking = -0.25f, Size = 57 }, TypeScale.None).Should().BeApproximately(-0.25f / 57, 1e-6f,
            "Material 3's Display Large tightens by its tracking over its size");
        TextTracking.Ems(Untracked with { Size = 0, Tracking = 2 }, TypeScale.None).Should().Be(0, "a style with no size has no ems");
        TextTracking.Ems(Untracked with { Tracking = 1.5f }, TypeScale.Proportional(2)).Should().BeApproximately(0.1f, 1e-6f,
            "the tracking of a style that grows by the platform keeps its ratio");
        TextTracking.Ems(Untracked with { Tracking = 1.5f, Scaling = TypeScaling.Linear(1, 2) }, TypeScale.Proportional(2))
            .Should().BeApproximately(0.05f, 1e-6f, "a style that grows linearly keeps its 1.5dp, half the ratio at 30dp");

        // The shell hands the paint that ratio, for the measure and for the raster alike.
        var shell = File.ReadAllText(Path.Combine(RepoRoot(), "src", "eQuantic.UI.Native.Shell.Android", "AndroidTextService.cs"));
        shell.Should().Contain("LetterSpacing = spacing", "the paint takes the spacing it is keyed by");
        System.Text.RegularExpressions.Regex.Matches(shell, @"PaintFor\([^;]*TextTracking\.Ems\(style, typeScale\)\)").Should().HaveCount(2,
            "the measure and the raster each ask for a paint spaced by the style's ems");
        var tracked = shell[shell.IndexOf("if (spacing != 0)", StringComparison.Ordinal)..];
        tracked = tracked[..tracked.IndexOf('}')];
        tracked.Should().Contain("paint.FontFeatureSettings = \"'liga' 0, 'clig' 0\";",
            "Android leaves the ligatures of a run spaced by less than 0.03em joined");
        tracked.Should().Contain("paint.LinearText = true;",
            "Android 9 rounds the spacing to a whole pixel, in the measure and in the raster apart, unless the paint is linear");
    }

    private static string RepoRoot([System.Runtime.CompilerServices.CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    [Fact]
    public void TheApproximateMeasurer_MeasuresTheTrackingTheShellsDraw()
    {
        var measurer = ApproximateTextMeasurer.Instance;
        (Width(measurer, Tracked) - Width(measurer, Untracked)).Should().BeApproximately(Run.Length * 2f, 0.01f);
        (Width(measurer, Tracked, 1.2f) - Width(measurer, Untracked, 1.2f)).Should().BeApproximately(Run.Length * 2.4f, 0.01f,
            "it measured the tracking at its unscaled size before, where the shells draw it scaled");
    }
}
